using Autodesk.Revit.Attributes;
using Nice3point.Revit.Toolkit.External;
using BIMSyncProViewCopy.ViewModels;
using BIMSyncProViewCopy.Views;

namespace BIMSyncProViewCopy.Commands
{
    [Transaction(TransactionMode.Manual)]
    public class StartupCommand : ExternalCommand
    {
        public override void Execute()
        {
            var viewModel = new BIMSyncProViewCopyViewModel(UiApplication);
            var window = new BIMSyncProViewCopyView { DataContext = viewModel };
            window.ShowDialog();
        }
    }
}