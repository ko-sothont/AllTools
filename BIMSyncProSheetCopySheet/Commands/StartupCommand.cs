using Autodesk.Revit.Attributes;
using Nice3point.Revit.Toolkit.External;
using BIMSyncProSheetCopy.ViewModels;
using BIMSyncProSheetCopy.Views;

namespace BIMSyncProSheetCopy.Commands
{
    [Transaction(TransactionMode.Manual)]
    public class StartupCommand : ExternalCommand
    {
        public override void Execute()
        {
            // Khởi tạo ViewModel truyền vào UiApplication
            var viewModel = new BIMSyncProSheetCopySheetViewModel(UiApplication);

            // Khởi tạo View và truyền ViewModel vào
            var view = new BIMSyncProSheetCopySheetView(viewModel);

            // Hiển thị cửa sổ
            view.ShowDialog();
        }
    }
}