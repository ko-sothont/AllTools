using System.Windows;
using ViewStateCopier.ViewModels;

namespace ViewStateCopier.Views
{
    public partial class ViewStateCopierView : Window
    {
        public ViewStateCopierView(ViewStateCopierViewModel viewModel)
        {
            InitializeComponent();
            // Liên kết giao diện với ViewModel
            DataContext = viewModel;
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            // Trả về True báo hiệu người dùng bấm Paste
            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}