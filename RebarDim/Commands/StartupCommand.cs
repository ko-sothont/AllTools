using Autodesk.Revit.Attributes;
using Nice3point.Revit.Toolkit.External;
using RebarDim.ViewModels;
using RebarDim.Views;

namespace RebarDim.Commands
{
    [Transaction(TransactionMode.Manual)]
    public class StartupCommand : ExternalCommand
    {
        public override void Execute()
        {
            var viewModel = new RebarDimViewModel(UiDocument);
            var view = new RebarDimView(viewModel);
            view.ShowDialog();
        }
    }
}