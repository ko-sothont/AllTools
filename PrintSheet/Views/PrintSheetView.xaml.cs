using System.Windows;
using PrintSheet.ViewModels;

namespace PrintSheet.Views
{
    public partial class PrintSheetView : Window
    {
        // Nhận ViewModel truyền vào từ StartupCommand
        public PrintSheetView(ExportViewModel viewModel)
        {
            InitializeComponent();

            // Bước quan trọng nhất: Gán ViewModel làm ngữ cảnh dữ liệu cho giao diện
            this.DataContext = viewModel;
        }

        // Đóng Form khi bấm Cancel
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void ListBoxItem_Selected(object sender, RoutedEventArgs e)
        {

        }

        private void BtnNext_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            if (TopNavMenu.SelectedIndex < TopNavMenu.Items.Count - 1)
            {
                TopNavMenu.SelectedIndex += 1;
            }
        }

        private void BtnBack_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            if (TopNavMenu.SelectedIndex > 0)
            {
                TopNavMenu.SelectedIndex -= 1;
            }
        }
    }
}