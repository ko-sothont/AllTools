using System.Windows;
using RebarDim.ViewModels;

namespace RebarDim.Views
{
    public partial class RebarDimView : Window
    {
        public RebarDimView(RebarDimViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;

            // Truyền hàm đóng và ẩn cửa sổ cho ViewModel
            if (viewModel.CloseAction == null)
                viewModel.CloseAction = new System.Action(this.Close);

            if (viewModel.HideAction == null)
                viewModel.HideAction = new System.Action(this.Hide);
        }
    }
}