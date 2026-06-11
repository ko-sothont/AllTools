using Autodesk.Revit.UI;
using BIMTreeManager.ViewModels;
using System.Windows.Controls;

namespace BIMTreeManager.Views
{
    /// <summary>
    /// Interaction logic for BIMTreeManagerView.xaml
    /// </summary>
    public partial class BIMTreeManagerView : Page, IDockablePaneProvider
    {
        // Constructor nhận ViewModel thông qua Dependency Injection
        public BIMTreeManagerView(BIMTreeManagerViewModel viewModel)
        {
            InitializeComponent();

            // Gán DataContext để XAML có thể Binding dữ liệu từ ViewModel
            DataContext = viewModel;
        }

        /// <summary>
        /// Hàm bắt buộc của IDockablePaneProvider để thiết lập trạng thái ban đầu của bảng
        /// </summary>
        public void SetupDockablePane(DockablePaneProviderData data)
        {
            data.FrameworkElement = this;
            data.InitialState = new DockablePaneState
            {
                DockPosition = DockPosition.Right, // Mặc định neo bên phải
                MinimumWidth = 400 // Chiều rộng tối thiểu để không bị bóp méo UI
            };
        }
    }
}