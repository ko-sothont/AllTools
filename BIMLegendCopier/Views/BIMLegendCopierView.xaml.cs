using System.Windows;
using BIMLegendCopier.ViewModels;

namespace BIMLegendCopier.Views
{
    public partial class BIMLegendCopierView : Window
    {
        public BIMLegendCopierView(BIMLegendCopierViewModel viewModel)
        {
            InitializeComponent();

            // Gắn ViewModel làm DataContext để kích hoạt toàn bộ Binding
            this.DataContext = viewModel;
        }

        // Đóng cửa sổ khi bấm Hủy
        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}