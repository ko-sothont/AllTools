using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BIMSyncPro.ViewModels
{
    public partial class SheetManagerViewModel : ObservableObject
    {
        private readonly Document _doc;

        [ObservableProperty]
        private string rulePrefix = "A-";

        [ObservableProperty]
        private int startNumber = 101;

        public ObservableCollection<View> UnplacedViews { get; set; } = new ObservableCollection<View>();

        public SheetManagerViewModel(Document doc)
        {
            _doc = doc;
            LoadUnplacedViews();
        }

        private void LoadUnplacedViews()
        {
            // 1. Tìm tất cả các View ĐÃ ĐƯỢC đặt lên Sheet
            var placedViewIds = new FilteredElementCollector(_doc)
                .OfClass(typeof(Viewport))
                .Cast<Viewport>()
                .Select(vp => vp.ViewId)
                .ToHashSet();

            // 2. Lọc CỰC KỲ NGHIÊM NGẶT các loại View không thể đặt lên Sheet
            var views = new FilteredElementCollector(_doc)
                .OfClass(typeof(View))
                .Cast<View>()
                .Where(v =>
                    !v.IsTemplate &&
                    !placedViewIds.Contains(v.Id) &&
                    v.ViewType != ViewType.Schedule &&
                    v.ViewType != ViewType.DrawingSheet &&    // KHÔNG đặt Sheet lên Sheet
                    v.ViewType != ViewType.ProjectBrowser &&  // Bỏ qua view hệ thống
                    v.ViewType != ViewType.SystemBrowser &&
                    v.ViewType != ViewType.Internal)
                .ToList();

            UnplacedViews.Clear();
            foreach (var v in views) UnplacedViews.Add(v);
        }

        [RelayCommand]
        private void CreateSheetsAndPlaceViews()
        {
            // Tìm Khung tên (TitleBlock) một cách an toàn
            var titleBlock = new FilteredElementCollector(_doc)
                .OfClass(typeof(FamilySymbol))
                .OfCategory(BuiltInCategory.OST_TitleBlocks)
                .WhereElementIsElementType()
                .FirstOrDefault();

            if (titleBlock == null)
            {
                MessageBox.Show("Không tìm thấy Khung tên (TitleBlock) nào trong dự án!", "Lỗi");
                return;
            }

            if (UnplacedViews.Count == 0)
            {
                MessageBox.Show("Không có View nào hợp lệ để tạo Sheet!", "Thông báo");
                return;
            }

            using (Transaction t = new Transaction(_doc, "Auto Create Sheets by Rule"))
            {
                t.Start();
                int currentNum = StartNumber;
                int successCount = 0;

                foreach (var view in UnplacedViews)
                {
                    try
                    {
                        // CHỐT CHẶN 1: Hỏi API xem View này có ĐƯỢC PHÉP đặt lên Sheet không
                        // Vì method này cần SheetId, ta phải tạo Sheet trước, test Viewport sau.
                        ViewSheet newSheet = ViewSheet.Create(_doc, titleBlock.Id);
                        newSheet.Name = view.Name;
                        newSheet.SheetNumber = $"{RulePrefix}{currentNum++}";

                        if (Viewport.CanAddViewToSheet(_doc, newSheet.Id, view.Id))
                        {
                            BoundingBoxUV outline = newSheet.Outline;
                            XYZ centerPoint = new XYZ((outline.Max.U + outline.Min.U) / 2, (outline.Max.V + outline.Min.V) / 2, 0);
                            Viewport.Create(_doc, newSheet.Id, view.Id, centerPoint);
                            successCount++;
                        }
                        else
                        {
                            // Nếu không cho phép đặt View, ta xóa cái Sheet vừa tạo rác đi
                            _doc.Delete(newSheet.Id);
                            currentNum--; // Lùi số đếm lại
                        }
                    }
                    catch (Exception ex)
                    {
                        // CHỐT CHẶN 2: Bỏ qua lỗi cục bộ của 1 View để chạy tiếp các View còn lại
                    }
                }
                t.Commit();

                MessageBox.Show($"Đã tạo và map thành công {successCount}/{UnplacedViews.Count} Views vào Sheet!", "Hoàn tất");

                // Nạp lại danh sách (để xóa các View đã xử lý khỏi UI)
                LoadUnplacedViews();
            }
        }
    }
}