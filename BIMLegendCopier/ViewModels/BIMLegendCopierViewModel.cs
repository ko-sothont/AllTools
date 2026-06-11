using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using BIMLegendCopier.Models;
using BIMLegendCopier.Services;
using Nice3point.Revit.Toolkit;

namespace BIMLegendCopier.ViewModels
{
    public partial class BIMLegendCopierViewModel : ObservableObject
    {
        private readonly LegendCopierService _copierService;
        private readonly Document _doc;

        // Backing field để lưu trữ TẤT CẢ sheet (phục vụ chức năng Search)
        private List<SheetItemModel> _allTargetSheets;

        // ==========================================
        // 1. CÁC THUỘC TÍNH BINDING LÊN GIAO DIỆN
        // ==========================================

        [ObservableProperty]
        private ObservableCollection<LegendItemModel> _legends;

        [ObservableProperty]
        private LegendItemModel _selectedLegend;

        [ObservableProperty]
        private ObservableCollection<SheetItemModel> _targetSheets;

        [ObservableProperty]
        private SheetItemModel _selectedReferenceSheet;

        [ObservableProperty]
        private string _searchText;

        [ObservableProperty]
        private bool _isSelectAll;

        // ==========================================
        // 2. KHỞI TẠO VÀ TẢI DỮ LIỆU TỪ REVIT
        // ==========================================

        public BIMLegendCopierViewModel(LegendCopierService copierService)
        {
            _copierService = copierService;

            // Nice3point Toolkit giúp lấy ActiveDocument gọn gàng
            _doc = Context.ActiveDocument;

            LoadData();
        }

        private void LoadData()
        {
            if (_doc == null) return;

            // 1. Tải danh sách Legend Views (Giữ nguyên)
            var legendViews = new FilteredElementCollector(_doc)
                .OfClass(typeof(View))
                .Cast<View>()
                .Where(v => v.ViewType == ViewType.Legend && !v.IsTemplate)
                .Select(v => new LegendItemModel { Name = v.Name, ViewId = v.Id })
                .OrderBy(l => l.Name)
                .ToList();

            Legends = new ObservableCollection<LegendItemModel>(legendViews);

            // 2. Tải danh sách tất cả các Sheets (CẬP NHẬT LOGIC ASSEMBLY VÀO ĐÂY)
            var sheets = new FilteredElementCollector(_doc)
                .OfCategory(BuiltInCategory.OST_Sheets)
                .WhereElementIsNotElementType()
                .Cast<ViewSheet>()
                .Select(s =>
                {
                    string displaySheetName = s.Name;

                    // Kiểm tra xem Sheet này có phải là của Assembly không
                    if (s.AssociatedAssemblyInstanceId != ElementId.InvalidElementId)
                    {
                        var assembly = _doc.GetElement(s.AssociatedAssemblyInstanceId);
                        if (assembly != null)
                        {
                            // Nếu có, ghép tên: "Sheet - 1FL..."
                            displaySheetName = $"{s.Name} - {assembly.Name}";
                        }
                    }

                    return new SheetItemModel
                    {
                        SheetNumber = s.SheetNumber,
                        SheetName = displaySheetName, // Dùng tên đã ghép
                        SheetId = s.Id,
                        IsSelected = false
                    };
                })
                .OrderBy(s => s.SheetNumber)
                .ToList();

            _allTargetSheets = sheets;
            TargetSheets = new ObservableCollection<SheetItemModel>(_allTargetSheets);

            // Chọn mặc định Legend đầu tiên
            SelectedLegend = Legends.FirstOrDefault();
        }

        // ==========================================
        // 3. XỬ LÝ LOGIC UI (TỰ ĐỘNG HÓA & LỌC TÌM KIẾM)
        // ==========================================

        // Hàm này tự động chạy mỗi khi người dùng đổi Legend ở thanh ComboBox
        partial void OnSelectedLegendChanged(LegendItemModel value)
        {
            if (value == null || _doc == null) return;

            SheetItemModel firstSheetWithLegend = null;

            foreach (var sheetModel in _allTargetSheets)
            {
                var sheet = _doc.GetElement(sheetModel.SheetId) as ViewSheet;

                // Kiểm tra xem Sheet này có chứa Legend đang được chọn chưa?
                bool hasLegend = sheet.GetAllViewports().Any(vpId =>
                {
                    var vp = _doc.GetElement(vpId) as Viewport;
                    return vp != null && vp.ViewId == value.ViewId;
                });

                if (hasLegend)
                {
                    // Nếu đã có, lưu lại làm Sheet gốc (Reference) và tự động BỎ TICK chọn để tránh dán đè
                    if (firstSheetWithLegend == null) firstSheetWithLegend = sheetModel;
                    sheetModel.IsSelected = false;
                }
            }

            // Tự động gán Sheet Gốc lên giao diện cho người dùng
            SelectedReferenceSheet = firstSheetWithLegend;
        }

        // Hàm này tự động chạy mỗi khi người dùng gõ chữ vào ô Tìm kiếm
        partial void OnSearchTextChanged(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                TargetSheets = new ObservableCollection<SheetItemModel>(_allTargetSheets);
            }
            else
            {
                var filtered = _allTargetSheets.Where(s =>
                    s.SheetNumber.IndexOf(value, System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    s.SheetName.IndexOf(value, System.StringComparison.OrdinalIgnoreCase) >= 0);

                TargetSheets = new ObservableCollection<SheetItemModel>(filtered);
            }
        }

        // Hàm này tự động chạy khi click chọn/bỏ chọn CheckBox "Select All"
        partial void OnIsSelectAllChanged(bool value)
        {
            foreach (var sheet in TargetSheets)
            {
                sheet.IsSelected = value;
            }
        }

        // ==========================================
        // 4. LỆNH THỰC THI (NÚT BẤM)
        // ==========================================

        [RelayCommand]
        private void ExecuteCopy(Window window)
        {
            if (SelectedLegend == null)
            {
                TaskDialog.Show("Cảnh báo", "Vui lòng chọn một Legend để copy.");
                return;
            }

            var selectedTargets = _allTargetSheets.Where(x => x.IsSelected).ToList();
            if (!selectedTargets.Any())
            {
                TaskDialog.Show("Cảnh báo", "Vui lòng đánh dấu tick chọn ít nhất một bản vẽ đích.");
                return;
            }

            ElementId refSheetId = SelectedReferenceSheet?.SheetId ?? ElementId.InvalidElementId;

            // Gọi thuật toán Copy từ Service
            var results = _copierService.ExecuteCopy(_doc, SelectedLegend.ViewId, refSheetId, selectedTargets);

            // Tổng hợp báo cáo kết quả
            int successCount = results.Count(x => x.Status == "Thành công");
            int skippedCount = results.Count(x => x.Status == "Bỏ qua");
            int errorCount = results.Count(x => x.Status == "Lỗi");

            string msg = $"Sao chép hoàn tất!\n\n" +
                         $"- Thành công: {successCount} bản vẽ\n" +
                         $"- Bỏ qua (Đã có sẵn): {skippedCount} bản vẽ\n" +
                         $"- Lỗi: {errorCount} bản vẽ";

            TaskDialog.Show("Kết quả Legend Copier", msg);

            // Đóng cửa sổ UI
            window?.Close();
        }
    }
}