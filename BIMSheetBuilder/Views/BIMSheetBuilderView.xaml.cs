using System.Windows;
using BIMSheetBuilder.ViewModels;

namespace BIMSheetBuilder.Views
{
    public partial class BIMSheetBuilderView : Window
    {
        public BIMSheetBuilderView(BIMSheetBuilderViewModel viewModel)
        {
            InitializeComponent();
            // Gắn cầu nối dữ liệu: Mọi binding trên XAML sẽ chọc vào viewModel này
            DataContext = viewModel;
        }

        // Nút Đóng cửa sổ (Không cần qua ViewModel vì chỉ là tác vụ UI thuần)
        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}