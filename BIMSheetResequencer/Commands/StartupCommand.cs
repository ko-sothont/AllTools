using System;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;
using Nice3point.Revit.Toolkit.External;
using BIMSheetResequencer.ViewModels;
using BIMSheetResequencer.Views;

namespace BIMSheetResequencer.Commands
{
    [UsedImplicitly]
    [Transaction(TransactionMode.Manual)]
    public class StartupCommand : ExternalCommand
    {
        public override void Execute()
        {
            try
            {
                // Truyền trực tiếp các công cụ từ Application vào ViewModel
                var viewModel = new BIMSheetResequencerViewModel(
                    BIMSheetResequencer.Application.Options,
                    BIMSheetResequencer.Application.ResequenceService,
                    BIMSheetResequencer.Application.Parser);

                var view = new Views.BIMSheetResequencerView(viewModel);
                view.ShowDialog();
            }
            catch (Exception ex)
            {
                TaskDialog.Show("Lỗi", ex.Message);
            }
        }

    }
}