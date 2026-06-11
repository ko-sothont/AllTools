using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using BIMSheetBuilder.Models;

namespace BIMSheetBuilder.Services
{
    public class SheetBuilderService
    {
        private readonly SheetNumberFormatter _formatter;

        public SheetBuilderService(SheetNumberFormatter formatter)
        {
            _formatter = formatter;
        }

        // =========================================================================
        // PHASE 1 & 2 & 3: Gom nhóm View và tạo dữ liệu Ảo (Preview)
        // =========================================================================
        public List<PlannedSheetModel> GeneratePreview(List<View> selectedViews, SheetCreationRule rule)
        {
            var plannedSheets = new List<PlannedSheetModel>();

            // 1. Chia nhóm các View theo quy tắc người dùng chọn
            IEnumerable<IGrouping<string, View>> groupedViews;

            switch (rule.GroupBy)
            {
                case GroupByRule.Level:
                    groupedViews = selectedViews.GroupBy(v => v.GenLevel != null ? v.GenLevel.Name : "(No Level)");
                    break;
                case GroupByRule.Discipline:
                    // Với View không có tham số Discipline, mặc định lấy Architectural
                    groupedViews = selectedViews.GroupBy(v => v.Discipline.ToString());
                    break;
                case GroupByRule.Zone:
                    groupedViews = selectedViews.GroupBy(v => v.LookupParameter("Zone")?.AsString() ?? "(No Zone)");
                    break;
                default:
                    // GroupByRule.None (Mỗi View 1 nhóm riêng)
                    groupedViews = selectedViews.GroupBy(v => v.Name);
                    break;
            }

            // 2. Chạy vòng lặp tạo cấu hình ảo
            int globalIndex = 1;

            foreach (var group in groupedViews.OrderBy(g => g.Key))
            {
                string groupKey = group.Key;
                var viewsInGroup = group.ToList();

                if (rule.Layout == PlacementLayout.SingleView)
                {
                    // Layout 1 View / 1 Sheet
                    foreach (var view in viewsInGroup)
                    {
                        var plan = new PlannedSheetModel
                        {
                            SheetNumber = _formatter.Format(rule.NumberFormat, globalIndex, groupKey, groupKey, "ARC"),
                            SheetName = _formatter.Format(rule.NamePattern, globalIndex, groupKey, groupKey, "ARC"),
                            SourceViews = new List<View> { view }
                        };
                        plannedSheets.Add(plan);
                        globalIndex++;
                    }
                }
                else
                {
                    // Layout nhiều View / 1 Sheet (Grid Layout)
                    // Cắt danh sách View thành từng cụm (chunks) theo số lượng ViewsPerSheet
                    for (int i = 0; i < viewsInGroup.Count; i += rule.ViewsPerSheet)
                    {
                        var chunk = viewsInGroup.Skip(i).Take(rule.ViewsPerSheet).ToList();
                        var plan = new PlannedSheetModel
                        {
                            SheetNumber = _formatter.Format(rule.NumberFormat, globalIndex, groupKey, groupKey, "ARC"),
                            SheetName = _formatter.Format(rule.NamePattern, globalIndex, groupKey, groupKey, "ARC"),
                            SourceViews = chunk
                        };
                        plannedSheets.Add(plan);
                        globalIndex++;
                    }
                }
            }

            return plannedSheets;
        }

        // =========================================================================
        // PHASE 5: TẠO SHEET THẬT (Chạy khi User bấm Create All)
        // =========================================================================
        public int CreateSheets(Document doc, List<PlannedSheetModel> plans, ElementId titleBlockId, SheetCreationRule rule)
        {
            int createdCount = 0;

            using (TransactionGroup tg = new TransactionGroup(doc, "BIMSync: Batch Create Sheets"))
            {
                tg.Start();

                foreach (var plan in plans)
                {
                    // Chỉ tạo những Sheet mà User check chọn
                    if (!plan.IsSelected) continue;

                    using (Transaction t = new Transaction(doc, $"Create Sheet {plan.SheetNumber}"))
                    {
                        t.Start();
                        try
                        {
                            // 1. Tạo Sheet
                            ViewSheet newSheet = ViewSheet.Create(doc, titleBlockId);

                            // Gán Tên và STT (có try/catch bọc nếu User lỡ nhập trùng số)
                            try
                            {
                                newSheet.SheetNumber = plan.SheetNumber;
                                newSheet.Name = string.IsNullOrWhiteSpace(plan.SheetName) ? "Unnamed" : plan.SheetName;
                            }
                            catch
                            {
                                // Conflict -> Tự động thêm đuôi ngẫu nhiên để không bị Crash
                                newSheet.SheetNumber = plan.SheetNumber + "_" + Guid.NewGuid().ToString().Substring(0, 4);
                            }

                            // 2. Rải View lên Sheet (Auto Place Views)
                            if (rule.AutoPlaceViews && plan.SourceViews.Any())
                            {
                                PlaceViewsOnSheet(doc, newSheet, plan.SourceViews, rule);
                            }

                            createdCount++;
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

            return createdCount;
        }

        // =========================================================================
        // THUẬT TOÁN ĐẶT TỌA ĐỘ VIEWPORT LÊN SHEET
        // =========================================================================
        private void PlaceViewsOnSheet(Document doc, ViewSheet sheet, List<View> views, SheetCreationRule rule)
        {
            // 1. TÌM TÂM KHUNG BẢN VẼ
            XYZ centerPoint = new XYZ(1.5, 1.0, 0);
            var titleBlock = new FilteredElementCollector(doc, sheet.Id)
                .OfCategory(BuiltInCategory.OST_TitleBlocks)
                .FirstOrDefault();

            if (titleBlock != null)
            {
                BoundingBoxXYZ bbox = titleBlock.get_BoundingBox(sheet);
                if (bbox != null)
                {
                    double centerX = (bbox.Min.X + bbox.Max.X) / 2.0;
                    double centerY = (bbox.Min.Y + bbox.Max.Y) / 2.0;
                    centerPoint = new XYZ(centerX - 0.2, centerY, 0);
                }
            }

            // 2. KHỞI TẠO VÀ CẮT VIEW (ĐẶT TẠM Ở TÂM)
            List<Viewport> placedViewports = new List<Viewport>();

            foreach (var view in views)
            {
                if (view is ViewPlan viewPlan)
                {
                    AutoCropView(doc, viewPlan); // Tự động cắt sát tòa nhà
                    Parameter annoCropParam = viewPlan.get_Parameter(BuiltInParameter.VIEWER_ANNOTATION_CROP_ACTIVE);
                    if (annoCropParam != null && !annoCropParam.IsReadOnly) annoCropParam.Set(1);
                }

                if (Viewport.CanAddViewToSheet(doc, sheet.Id, view.Id))
                {
                    // Tạo Viewport và ném tạm vào giữa tờ giấy
                    Viewport vp = Viewport.Create(doc, sheet.Id, view.Id, centerPoint);
                    placedViewports.Add(vp);
                }
            }

            // 3. THUẬT TOÁN BỐ TRÍ DYNAMIC (CHỐNG ĐÈ)
            if (placedViewports.Count > 0)
            {
                if (rule.Layout == PlacementLayout.SingleView || placedViewports.Count == 1)
                {
                    // Nếu chỉ có 1 View, đưa nó về chính giữa tâm là xong
                    placedViewports[0].SetBoxCenter(centerPoint);
                }
                else if (rule.Layout == PlacementLayout.GridLayout)
                {
                    // BƯỚC A: Tìm kích thước to nhất trong dàn Viewport vừa tạo
                    double maxWidth = 0;
                    double maxHeight = 0;

                    foreach (var vp in placedViewports)
                    {
                        // GetBoxOutline đo chính xác kích thước Dài x Rộng của Viewport trên tờ giấy
                        Outline outline = vp.GetBoxOutline();
                        double width = outline.MaximumPoint.X - outline.MinimumPoint.X;
                        double height = outline.MaximumPoint.Y - outline.MinimumPoint.Y;

                        if (width > maxWidth) maxWidth = width;
                        if (height > maxHeight) maxHeight = height;
                    }

                    // BƯỚC B: Tính số hàng và số cột cho lưới
                    int columns = (int)Math.Ceiling(Math.Sqrt(placedViewports.Count));
                    int rows = (int)Math.Ceiling((double)placedViewports.Count / columns);

                    // BƯỚC C: Thiết lập khoảng cách nhảy tự động (Kích thước to nhất + 0.1 feet viền hở)
                    double padding = 0.1; // ~30mm khoảng cách giữa các bản vẽ
                    double stepX = maxWidth + padding;
                    double stepY = maxHeight + padding;

                    // BƯỚC D: Dịch chuyển từng Viewport về đúng ô lưới của nó
                    for (int i = 0; i < placedViewports.Count; i++)
                    {
                        int row = i / columns;
                        int col = i % columns;

                        // Tính toán tọa độ lệch so với tâm để cụm lưới luôn nằm giữa tờ giấy
                        double offsetX = (col - (columns - 1) / 2.0) * stepX;
                        double offsetY = (row - (rows - 1) / 2.0) * stepY;

                        XYZ newPos = new XYZ(centerPoint.X + offsetX, centerPoint.Y - offsetY, 0);
                        placedViewports[i].SetBoxCenter(newPos);
                    }
                }
            }
        }

        // ==========================================================
        // THUẬT TOÁN AUTO-CROP: TỰ ĐỘNG CẮT VIEW ÔM SÁT TÒA NHÀ BẰNG CODE
        // ==========================================================
        private void AutoCropView(Document doc, ViewPlan viewPlan)
        {
            // 1. Chỉ quét những đối tượng "thực tế" (Loại bỏ hoàn toàn Detail Line rác, Text rác)
            var categories = new List<BuiltInCategory>
    {
        BuiltInCategory.OST_Grids,
        BuiltInCategory.OST_StructuralColumns,
        BuiltInCategory.OST_StructuralFraming,
        BuiltInCategory.OST_StructuralFoundation,
        BuiltInCategory.OST_Walls,
        BuiltInCategory.OST_Floors
    };

            var collector = new FilteredElementCollector(doc, viewPlan.Id)
                .WhereElementIsNotElementType()
                .WherePasses(new ElementMulticategoryFilter(categories));

            double minX = double.MaxValue, minY = double.MaxValue;
            double maxX = double.MinValue, maxY = double.MinValue;
            bool found = false;

            // 2. Tìm tọa độ giới hạn nhỏ nhất và lớn nhất của tòa nhà
            foreach (Element elem in collector)
            {
                BoundingBoxXYZ bbox = elem.get_BoundingBox(viewPlan);
                if (bbox != null)
                {
                    minX = Math.Min(minX, bbox.Min.X);
                    minY = Math.Min(minY, bbox.Min.Y);
                    maxX = Math.Max(maxX, bbox.Max.X);
                    maxY = Math.Max(maxY, bbox.Max.Y);
                    found = true;
                }
            }

            // 3. Gán viền cắt mới cho View
            if (found)
            {
                // Khoảng lề an toàn: 3.28 feet (Tương đương 1 mét để viền không sát rịt vào công trình)
                double margin = 3.28;

                BoundingBoxXYZ cropBox = viewPlan.CropBox;

                // Ép tọa độ X, Y mới (Giữ nguyên cao độ Z gốc)
                cropBox.Min = new XYZ(minX - margin, minY - margin, cropBox.Min.Z);
                cropBox.Max = new XYZ(maxX + margin, maxY + margin, cropBox.Max.Z);

                viewPlan.CropBox = cropBox;
                viewPlan.CropBoxActive = true;
                viewPlan.CropBoxVisible = false; // Ẩn luôn cái viền đen cho đẹp
            }
        }
    }
}