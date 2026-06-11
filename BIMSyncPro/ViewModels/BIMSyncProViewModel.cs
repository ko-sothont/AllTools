using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using BIMSyncPro.Views;

namespace BIMSyncPro.ViewModels
{
    public partial class BIMSyncProViewModel : ObservableObject
    {
        private readonly UIApplication _uiApp;
        private readonly Document _doc;

        // Các Module con quản lý từng Tab riêng biệt
        public CompareViewModel CompareVM { get; }
        public SheetManagerViewModel SheetManagerVM { get; }

        // SỬA Ở ĐÂY: Trả về đúng tên class AutoParamViewModel
        public AutoParamViewModel AutoParamVM { get; }

        public BIMSyncProViewModel(UIApplication uiApp)
        {
            _uiApp = uiApp;
            _doc = uiApp.ActiveUIDocument.Document;

            // Tìm file thứ 2 đang mở
            Document sourceDoc = GetSourceDocument();

            // Khởi tạo các module con
            CompareVM = new CompareViewModel(_doc, sourceDoc);
            SheetManagerVM = new SheetManagerViewModel(_doc);
            AutoParamVM = new AutoParamViewModel(_doc, _uiApp.Application);

            // HIỆN THÔNG BÁO NẾU THIẾU FILE (CHỈ MỞ 1 FILE)
            if (sourceDoc == null)
            {
                System.Windows.MessageBox.Show(
                    "Bạn chỉ đang mở 1 file Revit.\nTính năng 'Đồng bộ View Template' sẽ tạm thời vô hiệu hóa.\nVui lòng mở thêm 1 file chuẩn (File A) nếu muốn sử dụng tính năng này!",
                    "Cảnh báo thiếu dữ liệu",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Information);
            }
        }

        // Hàm hỗ trợ: Tìm file Revit khác đang mở để làm File A (File Chuẩn)
        private Document GetSourceDocument()
        {
            foreach (Document d in _uiApp.Application.Documents)
            {
                if (!d.IsLinked && d.Title != _doc.Title)
                {
                    return d;
                }
            }
            return null;
        }

        // Lệnh mở Popup So Sánh View Template
        [RelayCommand]
        private void OpenCompareWindow()
        {
            if (CompareVM == null || CompareVM.TemplateDifferences.Count == 0)
            {
                System.Windows.MessageBox.Show("Vui lòng mở thêm file chuẩn (File A) hoặc không có sự khác biệt nào cần đồng bộ!", "Thông báo");
                return;
            }

            // Mở cửa sổ CompareWindow và truyền CompareViewModel vào
            var compareWindow = new CompareWindow(CompareVM);
            compareWindow.ShowDialog();
        }
    }
}