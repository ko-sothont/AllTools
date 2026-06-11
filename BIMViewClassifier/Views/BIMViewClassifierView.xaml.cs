using System.Windows;
using BIMViewClassifier.ViewModels;

namespace BIMViewClassifier.Views
{
    /// <summary>
    /// Interaction logic for BIMViewClassifierView.xaml
    /// </summary>
    public partial class BIMViewClassifierView : Window
    {
        // Hệ thống DI sẽ tự động truyền BIMViewClassifierViewModel vào constructor này
        // khi bạn gọi Host.GetService<BIMViewClassifierView>() ở file Command.
        public BIMViewClassifierView(BIMViewClassifierViewModel viewModel)
        {
            InitializeComponent();

            // Liên kết (Binding) toàn bộ giao diện với ViewModel
            DataContext = viewModel;
        }
    }
}