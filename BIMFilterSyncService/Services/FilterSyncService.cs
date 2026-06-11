using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using BIMFilterSyncService.Models;

namespace BIMFilterSyncService.Services
{
    public class FilterSyncService : IFilterSyncService
    {
        // =========================================================================
        // 1. HÀM QUÉT SO SÁNH (Giữ nguyên như cũ)
        // =========================================================================
        public List<FilterDiffResult> GetDiffs(Document sourceDoc, Document targetDoc)
        {
            var diffs = new List<FilterDiffResult>();
            var sourceFilters = new FilteredElementCollector(sourceDoc).OfClass(typeof(ParameterFilterElement)).Cast<ParameterFilterElement>().ToList();
            var targetFilters = new FilteredElementCollector(targetDoc).OfClass(typeof(ParameterFilterElement)).Cast<ParameterFilterElement>().ToDictionary(f => f.Name, f => f, StringComparer.OrdinalIgnoreCase);

            foreach (var srcPfe in sourceFilters)
            {
                var srcSnap = FilterExtractor.Build(sourceDoc, srcPfe);
                if (!targetFilters.ContainsKey(srcPfe.Name))
                {
                    diffs.Add(new FilterDiffResult { Source = srcSnap, Target = null, Status = DiffStatus.New, SelectedAction = SyncAction.Add, RulesDiffText = "Filter mới, chưa có trong dự án." });
                }
                else
                {
                    var tgtPfe = targetFilters[srcPfe.Name];
                    var tgtSnap = FilterExtractor.Build(targetDoc, tgtPfe);
                    var diffResult = FilterDiffer.Compare(srcSnap, tgtSnap);
                    diffResult.SelectedAction = diffResult.IsIdentical ? SyncAction.Skip : SyncAction.Overwrite;
                    diffs.Add(diffResult);
                }
            }
            return diffs;
        }

        // =========================================================================
        // 2. HÀM THỰC THI (Đã loại bỏ gọi JSON, dùng chiến thuật Copy mồi)
        // =========================================================================
        public void ApplySync(Document sourceDoc, Document targetDoc, IEnumerable<FilterDiffResult> decisions)
        {
            using (TransactionGroup tg = new TransactionGroup(targetDoc, "BIMSync: Sync View Filters"))
            {
                tg.Start();
                CopyPasteOptions options = new CopyPasteOptions();
                options.SetDuplicateTypeNamesHandler(new HideAndAcceptDuplicateTypeNamesHandler());

                foreach (var diff in decisions)
                {
                    if (diff.SelectedAction == SyncAction.Skip) continue;

                    using (Transaction t = new Transaction(targetDoc, $"Sync Filter: {diff.Source.Name}"))
                    {
                        t.Start();
                        try
                        {
                            var srcFilter = new FilteredElementCollector(sourceDoc)
                                .OfClass(typeof(ParameterFilterElement))
                                .FirstOrDefault(f => f.Name.Equals(diff.Source.Name, StringComparison.OrdinalIgnoreCase)) as ParameterFilterElement;

                            if (srcFilter == null) continue;

                            switch (diff.SelectedAction)
                            {
                                case SyncAction.Add:
                                    ElementTransformUtils.CopyElements(sourceDoc, new List<ElementId> { srcFilter.Id }, targetDoc, Transform.Identity, options);
                                    break;

                                case SyncAction.Rename:
                                    string newName = diff.Source.Name + "_V2_" + Guid.NewGuid().ToString().Substring(0, 4);
                                    var copiedIds = ElementTransformUtils.CopyElements(sourceDoc, new List<ElementId> { srcFilter.Id }, targetDoc, Transform.Identity, options);
                                    if (copiedIds.Any())
                                    {
                                        var newFilter = targetDoc.GetElement(copiedIds.First()) as ParameterFilterElement;
                                        if (newFilter != null) newFilter.Name = newName;
                                    }
                                    break;

                                case SyncAction.Overwrite:
                                case SyncAction.Merge:
                                    // GỌI HÀM LÕI MỚI ĐỂ XỬ LÝ GỘP/ĐÈ
                                    ApplyOverwriteOrMerge(sourceDoc, targetDoc, srcFilter, diff, options);
                                    break;
                            }
                            t.Commit();
                        }
                        catch
                        {
                            t.RollBack();
                        }
                    }
                }
                tg.Assimilate();
            }
        }

        // =========================================================================
        // HÀM LÕI MỚI: Xử lý Merge/Overwrite mà không cần Parse JSON
        // =========================================================================
        private void ApplyOverwriteOrMerge(Document sourceDoc, Document targetDoc, ParameterFilterElement srcFilter, FilterDiffResult diff, CopyPasteOptions options)
        {
            var oldTargetFilter = new FilteredElementCollector(targetDoc)
                .OfClass(typeof(ParameterFilterElement))
                .Cast<ParameterFilterElement>()
                .FirstOrDefault(f => f.Name.Equals(diff.Source.Name, StringComparison.OrdinalIgnoreCase));

            // 1. Đổi tên Filter cũ để nhường chỗ trống (Tránh đụng tên khi copy mồi)
            if (oldTargetFilter != null) oldTargetFilter.Name = diff.Source.Name + "_TEMP_" + Guid.NewGuid().ToString().Substring(0, 4);

            // 2. Copy mồi Filter chuẩn từ Source sang Target (Revit tự động convert Rules và Shared Params 100%)
            var copiedIds = ElementTransformUtils.CopyElements(sourceDoc, new List<ElementId> { srcFilter.Id }, targetDoc, Transform.Identity, options);

            if (copiedIds.Any())
            {
                var copiedSourceFilter = targetDoc.GetElement(copiedIds.First()) as ParameterFilterElement;

                // 3. Rút ruột lấy Rules chuẩn từ bản copy
                ElementFilter validSourceRules = copiedSourceFilter.GetElementFilter();
                ICollection<ElementId> finalCategories;

                if (diff.SelectedAction == SyncAction.Merge && oldTargetFilter != null)
                {
                    // MERGE: Hợp nhất Categories (Union) bằng HashSet
                    var mergedCatIds = new HashSet<ElementId>(oldTargetFilter.GetCategories());
                    foreach (var catId in copiedSourceFilter.GetCategories()) mergedCatIds.Add(catId);
                    finalCategories = mergedCatIds.ToList();
                }
                else
                {
                    // OVERWRITE: Ép lấy toàn bộ Categories của Source
                    finalCategories = copiedSourceFilter.GetCategories();
                }

                // 4. Xóa bản copy mồi đi vì đã lấy xong dữ liệu cần thiết
                targetDoc.Delete(copiedSourceFilter.Id);

                if (oldTargetFilter != null)
                {
                    // 5. Trả lại tên cũ và gọi hàm Tái sinh (Để không làm mất màu sắc của View)
                    oldTargetFilter.Name = diff.Source.Name;
                    ReplaceFilterAndPreserveViews(targetDoc, oldTargetFilter, finalCategories, validSourceRules);
                }
                else
                {
                    // Nếu chưa từng tồn tại, tạo mới
                    ParameterFilterElement.Create(targetDoc, diff.Source.Name, finalCategories, validSourceRules);
                }
            }
            else
            {
                // Fail safe: Trả lại tên nếu quá trình copy mồi bị xịt
                if (oldTargetFilter != null) oldTargetFilter.Name = diff.Source.Name;
            }
        }

        // =========================================================================
        // HÀM HỖ TRỢ ĐẶC BIỆT: Tái sinh Filter nhưng GIỮ NGUYÊN MÀU SẮC của các View
        // =========================================================================
        private void ReplaceFilterAndPreserveViews(Document targetDoc, ParameterFilterElement oldFilter, ICollection<ElementId> newCategories, ElementFilter newRules)
        {
            var viewsToRestore = new List<View>();
            var overridesMap = new Dictionary<ElementId, OverrideGraphicSettings>();
            var visibilityMap = new Dictionary<ElementId, bool>();

            // 1. Quét tìm tất cả các View đang dùng Filter này để Backup màu sắc (Graphic Overrides)
            var allViews = new FilteredElementCollector(targetDoc)
                .OfClass(typeof(View))
                .Cast<View>()
                .Where(v => !v.IsTemplate && v.AreGraphicsOverridesAllowed());

            foreach (var view in allViews)
            {
                if (view.GetFilters().Contains(oldFilter.Id))
                {
                    viewsToRestore.Add(view);
                    overridesMap[view.Id] = view.GetFilterOverrides(oldFilter.Id);
                    visibilityMap[view.Id] = view.GetFilterVisibility(oldFilter.Id);
                }
            }

            // 2. Lưu lại tên và XÓA Filter cũ (Revit API bắt buộc phải xóa mới đổi được Category)
            string filterName = oldFilter.Name;
            targetDoc.Delete(oldFilter.Id);

            // 3. Tạo Filter mới tinh với Categories và Rules chuẩn vừa trộn
            ParameterFilterElement newFilter = ParameterFilterElement.Create(targetDoc, filterName, newCategories, newRules);

            // 4. Bơm trả Filter mới vào các View cũ và ốp lại màu sắc Backup!
            foreach (var view in viewsToRestore)
            {
                try
                {
                    view.AddFilter(newFilter.Id);
                    view.SetFilterOverrides(newFilter.Id, overridesMap[view.Id]);
                    view.SetFilterVisibility(newFilter.Id, visibilityMap[view.Id]);
                }
                catch { }
            }
        }

        private class HideAndAcceptDuplicateTypeNamesHandler : IDuplicateTypeNamesHandler
        {
            public DuplicateTypeAction OnDuplicateTypeNamesFound(DuplicateTypeNamesHandlerArgs args)
            {
                return DuplicateTypeAction.UseDestinationTypes;
            }
        }
    }
}