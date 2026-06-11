using System.Windows;
using TopoPointCopier.ViewModels;

namespace TopoPointCopier.Views;

public partial class TopoPointCopierView : Window
{
    public TopoPointCopierView(TopoPointCopierViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        if (DataContext is TopoPointCopierViewModel vm)
        {
            vm.CloseAction = () => this.Close();
            vm.HideAction = () => this.Hide();

            // Ép cửa sổ trồi lên trên cùng sau khi Pick xong
            vm.ShowAction = () =>
            {
                this.Show();
                this.Activate();
            };
        }
    }
}