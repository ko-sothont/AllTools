using Autodesk.Revit.Attributes;
using PrintSheet.ViewModels;
using PrintSheet.Views;
using PrintSheet.Utils; // Thêm namespace chứa RevitExportService
using Nice3point.Revit.Toolkit.External;
using JetBrains.Annotations;

namespace PrintSheet.Commands
{
    /// <summary>
    ///     External command entry point.
    /// </summary>
    [UsedImplicitly]
    [Transaction(TransactionMode.Manual)]
    public class StartupCommand : ExternalCommand
    {
        public override void Execute()
        {
            // Trong Nice3point.ExternalCommand, property Document được kế thừa sẵn từ môi trường Revit hiện tại.

            // 1. Khởi tạo Service và truyền Document vào để giao tiếp với Revit API
            var exportService = new RevitExportService(Document);

            // 2. Bơm Service vào ViewModel
            var viewModel = new ExportViewModel(exportService);

            // 3. Khởi tạo View, gán ViewModel làm DataContext và hiển thị
            var view = new PrintSheetView(viewModel);
            view.ShowDialog();
        }
    }
}