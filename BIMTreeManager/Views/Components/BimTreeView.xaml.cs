using BIMTreeManager.Models;
using BIMTreeManager.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace BIMTreeManager.Views.Components
{
    public partial class BimTreeView : UserControl
    {
        public BimTreeView()
        {
            InitializeComponent();
        }

        // Bắt sự kiện khi người dùng click vào một dòng trên Cây
        private void TreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            // Ép kiểu DataContext về TreeViewModel
            if (DataContext is TreeViewModel viewModel)
            {
                // Truyền Node đang được chọn xuống ViewModel
                viewModel.SelectedNode = e.NewValue as TreeNodeModel;
            }
        }
    }
}