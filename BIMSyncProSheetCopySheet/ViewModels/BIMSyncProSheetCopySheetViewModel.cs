using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using BIMSyncProSheetCopy.Models;
using BIMSyncProSheetCopy.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.ComponentModel;
using System.Windows.Data;

namespace BIMSyncProSheetCopy.ViewModels
{
    public partial class BIMSyncProSheetCopySheetViewModel : ObservableObject
    {
        private readonly UIApplication _uiApp;
        private Document _sourceDoc;
        private Document _targetDoc;

        [ObservableProperty]
        private string _status = "Đang tải dữ liệu...";

        [ObservableProperty]
        private ObservableCollection<SheetItem> _availableSheets = new ObservableCollection<SheetItem>();

        // Khai báo SearchText dùng ObservableProperty của CommunityToolkit
        [ObservableProperty]
        private string _searchText = string.Empty;

        // CommunityToolkit tự động gọi hàm này mỗi khi người dùng gõ chữ vào SearchText
        partial void OnSearchTextChanged(string value)
        {
            RegularSheetsView?.Refresh();
            AssemblySheetsView?.Refresh();
        }

        // 2 Bộ lọc hiển thị dành cho View (UI sẽ bind vào 2 biến này)
        public ICollectionView RegularSheetsView { get; private set; }
        public ICollectionView AssemblySheetsView { get; private set; }

        // ĐÃ SỬA LỖI: Đổi SheetSnapshot thành SheetItem để khớp 100% với dữ liệu nạp vào
        public ObservableCollection<SheetItem> RegularSheets { get; set; } = new ObservableCollection<SheetItem>();
        public ObservableCollection<SheetItem> AssemblySheets { get; set; } = new ObservableCollection<SheetItem>();

        public BIMSyncProSheetCopySheetViewModel(UIApplication uiApp)
        {
            _uiApp = uiApp;
            LoadRealSheets();
        }

        private void LoadRealSheets()
        {
            _targetDoc = _uiApp.ActiveUIDocument.Document;

            // Tìm file thứ 2 đang mở để làm file Nguồn
            _sourceDoc = _uiApp.Application.Documents.Cast<Document>()
                .FirstOrDefault(d => d.Title != _targetDoc.Title && !d.IsLinked);

            if (_sourceDoc == null)
            {
                Status = "Lỗi: Hãy mở thêm 1 file Revit để lấy dữ liệu!";
                return;
            }

            // 1. XÓA SẠCH DỮ LIỆU CŨ TRƯỚC KHI NẠP MỚI
            if (AvailableSheets != null) AvailableSheets.Clear();
            if (RegularSheets != null) RegularSheets.Clear();
            if (AssemblySheets != null) AssemblySheets.Clear();

            // Lấy danh sách Sheet từ file nguồn
            var sheets = new FilteredElementCollector(_sourceDoc)
                .OfClass(typeof(ViewSheet))
                .Cast<ViewSheet>()
                .Where(s => !s.IsTemplate)
                .OrderBy(s => s.SheetNumber);

            // 2. VÒNG LẶP PHÂN LOẠI SHEET
            foreach (var s in sheets)
            {
                // Lấy tên Assembly (Nếu có)
                string asmName = "";
                if (s.AssociatedAssemblyInstanceId != ElementId.InvalidElementId)
                {
                    var asm = _sourceDoc.GetElement(s.AssociatedAssemblyInstanceId);
                    if (asm != null) asmName = asm.Name;
                }

                // Khởi tạo Item truyền đủ thuộc tính
                var item = new SheetItem
                {
                    Id = s.Id,
                    SheetNumber = s.SheetNumber,
                    SheetName = s.Name,
                    AssemblyName = asmName
                };

                // Phân loại
                if (s.AssociatedAssemblyInstanceId != ElementId.InvalidElementId)
                    AssemblySheets.Add(item); // Bảng phải
                else
                    RegularSheets.Add(item);  // Bảng trái

                AvailableSheets.Add(item);
            }
            RegularSheetsView = CollectionViewSource.GetDefaultView(RegularSheets);
            RegularSheetsView.Filter = FilterSheetLogic;

            AssemblySheetsView = CollectionViewSource.GetDefaultView(AssemblySheets);
            AssemblySheetsView.Filter = FilterSheetLogic;
        }

         [RelayCommand]
        private void RunCopy() // Không cần object parameter nữa
        {
            if (_sourceDoc == null) return;

            // Gom Sheet siêu tốc bằng LINQ: Chỉ lấy những thằng nào có CheckBox đang tick
            var selectedSheets = RegularSheets.Where(x => x.IsSelected)
                                .Concat(AssemblySheets.Where(x => x.IsSelected))
                                .ToList();

            if (selectedSheets.Count == 0)
            {
                TaskDialog.Show("Cảnh báo", "Vui lòng chọn ít nhất 1 Sheet để copy!");
                return;
            }

            Status = $"Đang tiến hành copy {selectedSheets.Count} sheets...";

            List<ElementId> selectedIds = selectedSheets.Select(s => s.Id).ToList();

            // Gọi Service thực thi
            var service = new SheetCopyService();
            service.Run(_sourceDoc, _targetDoc, selectedIds);

            Status = "Hoàn tất copy thành công!";
            TaskDialog.Show("Kết quả", "Đã xử lý xong các Sheet. Kiểm tra Project Browser.");
        }
        private bool FilterSheetLogic(object item)
        {
            if (string.IsNullOrWhiteSpace(SearchText)) return true; // Trống thì hiện hết

            var sheet = item as SheetItem;
            if (sheet == null) return false;

            string search = SearchText.ToLower();
            bool matchNumber = sheet.SheetNumber?.ToLower().Contains(search) ?? false;
            bool matchName = sheet.SheetName?.ToLower().Contains(search) ?? false;

            return matchNumber || matchName;
        }
    }
}