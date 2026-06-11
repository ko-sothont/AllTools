using System;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;
using Nice3point.Revit.Toolkit.External;
using BIMSheetBuilder.Services;
using BIMSheetBuilder.ViewModels;
using BIMSheetBuilder.Views;

namespace BIMSheetBuilder.Commands
{
    [UsedImplicitly]
    [Transaction(TransactionMode.Manual)]
    public class StartupCommand : ExternalCommand
    {
        public override void Execute()
        {
            try
            {
                // 1. Khởi tạo các Service (Thuật toán lõi)
                var formatter = new SheetNumberFormatter();
                var builderService = new SheetBuilderService(formatter);

                // 2. Khởi tạo ViewModel và truyền Service vào (Cầu nối)
                var viewModel = new BIMSheetBuilderViewModel(builderService);

                // 3. Khởi tạo View và truyền ViewModel vào (Giao diện)
                var view = new BIMSheetBuilderView(viewModel);

                // Hiển thị cửa sổ
                view.ShowDialog();
            }
            catch (Exception ex)
            {
                TaskDialog.Show("Lỗi khởi động", $"Không thể mở Sheet Builder:\n{ex.Message}");
            }
        }
    }
}