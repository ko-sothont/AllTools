using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using BIMSyncProViewCopy.Models;

namespace BIMSyncProViewCopy.Models
{
    public class ViewCopyService
    {
        // PHÂN LOẠI VIEW THEO YÊU CẦU F6
        private readonly List<ViewType> _supportedViewTypes = new List<ViewType>
        {
            ViewType.FloorPlan, ViewType.CeilingPlan, ViewType.EngineeringPlan,
            ViewType.Section, ViewType.Elevation, ViewType.ThreeD,
            ViewType.DraftingView, ViewType.Legend, ViewType.Schedule
        };

        public int Run(Document sourceDoc, Document targetDoc, List<ElementId> viewIds)
        {
            // PHASE 1: VALIDATION
            if (targetDoc.IsReadOnly) throw new Exception("File đích đang ở chế độ Read-Only.");

            var validViewIds = new List<ElementId>();
            foreach (var id in viewIds)
            {
                if (sourceDoc.GetElement(id) is View v && !v.IsTemplate && _supportedViewTypes.Contains(v.ViewType))
                {
                    validViewIds.Add(id);
                }
            }

            // PHASE 2: BUILD SNAPSHOTS
            var snapshots = new List<ViewSnapshot>();
            foreach (var id in validViewIds)
            {
                snapshots.Add(BuildSnapshot(sourceDoc, id));
            }

            // PHASE 3 & 4: DETECT & RESOLVE CONFLICTS (Auto Resolver theo Policy mặc định)
            var resolutionMap = ResolveConflicts(targetDoc, snapshots);

            // ĐÃ SỬA: Đưa biến này ra bên ngoài khối TransactionGroup
            int successCount = 0;

            using (TransactionGroup tg = new TransactionGroup(targetDoc, "Copy Views Batch"))
            {
                tg.Start();
                var idMap = new Dictionary<ElementId, ElementId>(); // Lưu ánh xạ OldId -> NewId

                // PHASE 5: PRE-COPY DEPENDENCIES (Templates)
                EnsureViewTemplates(sourceDoc, targetDoc, snapshots);

                // PHASE 6: COPY VIEWS
                foreach (var snapshot in snapshots)
                {
                    ResolutionAction action = resolutionMap.ContainsKey(snapshot.Name) ? resolutionMap[snapshot.Name] : ResolutionAction.Overwrite;
                    if (action == ResolutionAction.Skip) continue;

                    using (Transaction t = new Transaction(targetDoc, $"Copy View: {snapshot.Name}"))
                    {
                        FailureHandlingOptions failOpt = t.GetFailureHandlingOptions();
                        failOpt.SetFailuresPreprocessor(new WarningSwallower());
                        t.SetFailureHandlingOptions(failOpt);
                        t.Start();
                        try
                        {
                            ElementId newViewId = CopyOneView(sourceDoc, snapshot, targetDoc, action);
                            if (newViewId != null && newViewId != ElementId.InvalidElementId)
                            {
                                idMap[snapshot.Id] = newViewId;
                                successCount++;
                            }
                            t.Commit();
                        }
                        catch (Exception)
                        {
                            t.RollBack();
                        }
                    }
                }

                // PHASE 7: APPLY POST-COPY SETTINGS
                foreach (var kvp in idMap)
                {
                    using (Transaction t = new Transaction(targetDoc, "Apply View Settings"))
                    {
                        t.Start();
                        ApplyViewSettings(targetDoc, kvp.Value, snapshots.First(s => s.Id == kvp.Key));
                        t.Commit();
                    }
                }

                tg.Assimilate(); // Gom tất cả thành 1 bước Undo
            }

            // Bây giờ lệnh return đã có thể nhìn thấy biến successCount
            return successCount;
        }

        // ==========================================
        // CÁC HÀM THỰC THI CHI TIẾT THEO PSEUDOCODE
        // ==========================================

        private ViewSnapshot BuildSnapshot(Document doc, ElementId viewId)
        {
            View view = doc.GetElement(viewId) as View;
            var snapshot = new ViewSnapshot
            {
                Id = view.Id,
                Name = view.Name,
                ViewType = view.ViewType,
                //Scale = view.Scale
            };
            // 1. BẪY LỖI SCALE: Bảng thống kê (Schedule) không có Tỷ lệ, sẽ văng lỗi nếu gọi trực tiếp
            try
            {
                snapshot.Scale = view.Scale;
            }
            catch
            {
                snapshot.Scale = 1; // Gán mặc định nếu không có
            }

            // Bẫy lỗi an toàn: Không phải View nào cũng có DetailLevel (VD: Legend, Drafting View)
            try
            {
                snapshot.DetailLevel = (int)view.DetailLevel;
            }
            catch
            {
                snapshot.DetailLevel = 0; // Gán mặc định nếu không có
            }

            // Bẫy lỗi an toàn: Không phải View nào cũng có Discipline
            try
            {
                snapshot.Discipline = (int)view.Discipline;
            }
            catch
            {
                snapshot.Discipline = 0; // Gán mặc định nếu không có
            }

            if (view.GenLevel != null) snapshot.LevelName = view.GenLevel.Name;
            if (view.ViewTemplateId != ElementId.InvalidElementId) snapshot.TemplateName = doc.GetElement(view.ViewTemplateId).Name;

            // Đọc Parameters
            foreach (Parameter param in view.Parameters)
            {
                if (!param.IsReadOnly && (param.IsShared || param.Id.IntegerValue > 0))
                {
                    snapshot.Parameters[param.Definition.Name] = param.AsValueString() ?? param.AsString();
                }
            }
            return snapshot;
        }
        private Dictionary<string, ResolutionAction> ResolveConflicts(Document targetDoc, List<ViewSnapshot> snapshots)
        {
            var map = new Dictionary<string, ResolutionAction>();
            var existingNames = new FilteredElementCollector(targetDoc).OfClass(typeof(View)).Cast<View>().Select(v => v.Name).ToList();

            foreach (var s in snapshots)
            {
                // Mặc định tự động Rename nếu trùng (F2)
                map[s.Name] = existingNames.Contains(s.Name) ? ResolutionAction.Rename : ResolutionAction.Overwrite;
            }
            return map;
        }

        private ElementId CopyOneView(Document sourceDoc, ViewSnapshot snapshot, Document targetDoc, ResolutionAction resolution)
        {
            string targetName = snapshot.Name;
            if (resolution == ResolutionAction.Rename)
            {
                targetName = snapshot.Name + "_v2"; // Xử lý đơn giản, thực tế cần check vòng lặp while
            }

            View newView = null;

            switch (snapshot.ViewType)
            {
                case ViewType.FloorPlan:
                case ViewType.CeilingPlan:
                case ViewType.EngineeringPlan:
                    Level level = FindLevelByName(targetDoc, snapshot.LevelName);
                    if (level == null) throw new Exception($"Target thiếu level: {snapshot.LevelName}");

                    ViewFamily type = snapshot.ViewType == ViewType.FloorPlan ? ViewFamily.FloorPlan : ViewFamily.CeilingPlan;
                    ElementId vfId = FindViewFamilyType(targetDoc, type);
                    newView = ViewPlan.Create(targetDoc, vfId, level.Id);
                    newView.Name = targetName;
                    return newView.Id;

                case ViewType.Section:
                case ViewType.Elevation:
                case ViewType.DraftingView:
                case ViewType.Detail:
                case ViewType.Legend:
                case ViewType.Schedule:
                    // Dùng CopyElements để giữ BoundingBox / Marker / Detail Items
                    CopyPasteOptions options = new CopyPasteOptions();
                    options.SetDuplicateTypeNamesHandler(new HideAndAcceptDuplicateTypeNamesHandler());
                    var copiedIds = ElementTransformUtils.CopyElements(sourceDoc, new List<ElementId> { snapshot.Id }, targetDoc, Transform.Identity, options);

                    newView = targetDoc.GetElement(copiedIds.First()) as View;
                    if (newView != null) newView.Name = targetName;
                    return newView?.Id;

                case ViewType.ThreeD:
                    ElementId vf3dId = FindViewFamilyType(targetDoc, ViewFamily.ThreeDimensional);
                    newView = View3D.CreateIsometric(targetDoc, vf3dId);
                    newView.Name = targetName;
                    return newView.Id;

                default:
                    return ElementId.InvalidElementId;
            }
        }

        private void EnsureViewTemplates(Document sourceDoc, Document targetDoc, List<ViewSnapshot> snapshots)
        {
            var neededTemplates = snapshots.Select(s => s.TemplateName).Where(n => !string.IsNullOrEmpty(n)).Distinct().ToList();
            var existingTemplates = new FilteredElementCollector(targetDoc).OfClass(typeof(View)).Cast<View>().Where(v => v.IsTemplate).Select(v => v.Name).ToList();

            var templatesToCopy = new List<ElementId>();
            foreach (var name in neededTemplates)
            {
                if (!existingTemplates.Contains(name))
                {
                    View srcTemplate = new FilteredElementCollector(sourceDoc).OfClass(typeof(View)).Cast<View>().FirstOrDefault(v => v.IsTemplate && v.Name == name);
                    if (srcTemplate != null) templatesToCopy.Add(srcTemplate.Id);
                }
            }

            if (templatesToCopy.Any())
            {
                using (Transaction t = new Transaction(targetDoc, "Copy View Templates"))
                {
                    t.Start();
                    CopyPasteOptions options = new CopyPasteOptions();
                    options.SetDuplicateTypeNamesHandler(new HideAndAcceptDuplicateTypeNamesHandler());
                    ElementTransformUtils.CopyElements(sourceDoc, templatesToCopy, targetDoc, Transform.Identity, options);
                    t.Commit();
                }
            }
        }

        private void ApplyViewSettings(Document targetDoc, ElementId newViewId, ViewSnapshot snapshot)
        {
            View view = targetDoc.GetElement(newViewId) as View;
            if (view == null) return;

            // 1. Re-link Template
            if (!string.IsNullOrEmpty(snapshot.TemplateName))
            {
                View template = new FilteredElementCollector(targetDoc).OfClass(typeof(View)).Cast<View>().FirstOrDefault(v => v.IsTemplate && v.Name == snapshot.TemplateName);
                if (template != null) view.ViewTemplateId = template.Id;
            }

            // 2. Set Parameters (Gồm cả Browser Organization F3)
            foreach (var kvp in snapshot.Parameters)
            {
                Parameter p = view.LookupParameter(kvp.Key);
                if (p != null && !p.IsReadOnly && kvp.Value != null)
                {
                    try { p.Set(kvp.Value); } catch { /* Ignore type mismatch */ }
                }
            }
        }

        // HÀM BỔ TRỢ TÌM KIẾM
        private Level FindLevelByName(Document doc, string name)
        {
            var levels = new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>().ToList();

            // Tìm level có tên y hệt file nguồn
            Level level = levels.FirstOrDefault(l => l.Name == name);

            // FALLBACK AN TOÀN: Nếu file đích không có level đó (VD: 1FL), 
            // tự động lấy Level đầu tiên tìm thấy (VD: Level 1) để View vẫn được tạo ra.
            if (level == null)
            {
                level = levels.FirstOrDefault();
            }

            return level;
        }
        private ElementId FindViewFamilyType(Document doc, ViewFamily viewFamily) => new FilteredElementCollector(doc).OfClass(typeof(ViewFamilyType)).Cast<ViewFamilyType>().FirstOrDefault(v => v.ViewFamily == viewFamily)?.Id ?? ElementId.InvalidElementId;
    }

    public class HideAndAcceptDuplicateTypeNamesHandler : IDuplicateTypeNamesHandler
    {
        public DuplicateTypeAction OnDuplicateTypeNamesFound(DuplicateTypeNamesHandlerArgs args)
        {
            return DuplicateTypeAction.UseDestinationTypes; // Ưu tiên type ở Target
        }
    }
    // CLASS MỚI: Tự động xóa bỏ các hộp thoại Cảnh báo (Warning) của Revit
    public class WarningSwallower : IFailuresPreprocessor
    {
        public FailureProcessingResult PreprocessFailures(FailuresAccessor a)
        {
            IList<FailureMessageAccessor> failures = a.GetFailureMessages();
            foreach (FailureMessageAccessor f in failures)
            {
                // Nếu đây chỉ là Warning (như lỗi đổi tên trùng lặp), thì tự động nuốt (Delete) nó
                if (f.GetSeverity() == FailureSeverity.Warning)
                {
                    a.DeleteWarning(f);
                }
            }
            return FailureProcessingResult.Continue;
        }
    }
}