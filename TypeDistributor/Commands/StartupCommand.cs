using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Nice3point.Revit.Extensions.UI;
using Nice3point.Revit.Toolkit.External;
using TypeDistributor.ViewModels;
using TypeDistributor.Views;

namespace TypeDistributor.Commands;

[Transaction(TransactionMode.Manual)]
public class StartupCommand : ExternalCommand
{
    public override void Execute()
    {
        // 1. Khởi tạo ViewModel, truyền Document hiện hành vào để xử lý dữ liệu
        var viewModel = new TypeDistributorViewModel(Context.ActiveDocument);

        // 2. Khởi tạo View và gán DataContext
        var view = new TypeDistributorView
        {
            DataContext = viewModel
        };

        // 3. Hiển thị cửa sổ Modeless, gán MainWindowHandle để Revit sở hữu cửa sổ này
        view.Show(Context.UiApplication.MainWindowHandle);
    }
}