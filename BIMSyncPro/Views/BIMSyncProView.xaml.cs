using System.Windows;
using BIMSyncPro.ViewModels;

namespace BIMSyncPro.Views
{
    public partial class BIMSyncProView : Window
    {
        public BIMSyncProView(BIMSyncProViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel; // Quan trọng: Gắn kết MVVM
        }
    }
}