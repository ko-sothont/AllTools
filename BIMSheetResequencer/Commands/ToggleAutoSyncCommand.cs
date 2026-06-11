using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;
using Nice3point.Revit.Toolkit.External;
using BIMSheetResequencer.Models;

namespace BIMSheetResequencer.Commands
{
    [UsedImplicitly]
    [Transaction(TransactionMode.Manual)]
    public class ToggleAutoSyncCommand : ExternalCommand
    {
        public override void Execute()
        {
            // Lấy Options trực tiếp từ Application
            var options = BIMSheetResequencer.Application.Options;
            options.AutoResequence = !options.AutoResequence;

            string status = options.AutoResequence ? "ĐÃ BẬT (ON)" : "ĐÃ TẮT (OFF)";
            TaskDialog.Show("Auto-Resequence", $"Trạng thái: {status}");
        }
    }
}