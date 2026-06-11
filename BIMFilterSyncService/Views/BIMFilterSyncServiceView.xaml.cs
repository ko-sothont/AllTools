using System.Windows;
using BIMFilterSyncService.ViewModels;

namespace BIMFilterSyncService.Views
{
    public partial class BIMFilterSyncServiceView : Window
    {
        // Nhận ViewModel từ Dependency Injection
        public BIMFilterSyncServiceView(BIMFilterSyncServiceViewModel viewModel)
        {
            InitializeComponent();

            // Gắn ViewModel làm nguồn dữ liệu (DataContext) cho giao diện XAML
            this.DataContext = viewModel;
        }
    }
}