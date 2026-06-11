using System.Windows;
using System.Windows.Controls;
using TypeDistributor.Models;
using TypeDistributor.ViewModels;

namespace TypeDistributor.Views;

public partial class TypeDistributorView : Window
{
    public TypeDistributorView()
    {
        InitializeComponent();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
    }

    // Sự kiện khi người dùng click chọn một dòng trong TreeView
    private void TreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (DataContext is TypeDistributorViewModel viewModel)
        {
            // Nếu click trúng Family (Cấp 2)
            if (e.NewValue is FamilyItem selectedFamily)
            {
                viewModel.SelectedFamily = selectedFamily;
            }
            // Nếu click trúng Category (Cấp 1) -> Không làm gì hoặc clear list Type
            else if (e.NewValue is CategoryItem)
            {
                viewModel.SelectedFamily = null;
            }
        }
    }
}