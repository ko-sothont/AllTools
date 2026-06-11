using Autodesk.Revit.Attributes;
using Nice3point.Revit.Toolkit.External;
using BIMSyncPro.ViewModels;
using BIMSyncPro.Views;

namespace BIMSyncPro.Commands
{
    [Transaction(TransactionMode.Manual)]
    public class StartupCommand : ExternalCommand
    {
        public override void Execute()
        {
            // Khởi tạo ViewModel và truyền Document hiện hành
            var viewModel = new BIMSyncProViewModel(UiApplication);

            // Khởi tạo View, gắn DataContext và hiển thị
            var view = new BIMSyncProView(viewModel);
            view.ShowDialog();
        }
    }
}