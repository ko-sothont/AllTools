using System;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;
using Nice3point.Revit.Toolkit.External;
using BIMLegendCopier.Services;
using BIMLegendCopier.ViewModels;
using BIMLegendCopier.Views;

namespace BIMLegendCopier.Commands
{
    [UsedImplicitly]
    [Transaction(TransactionMode.Manual)]
    public class StartupCommand : ExternalCommand
    {
        public override void Execute()
        {
            try
            {
                // 1. Khởi tạo các Services (Thuật toán vị trí & Lệnh copy)
                var positioner = new LegendPositioner();
                var copierService = new LegendCopierService(positioner);

                // 2. Khởi tạo ViewModel (Cầu nối dữ liệu)
                var viewModel = new BIMLegendCopierViewModel(copierService);

                // 3. Khởi tạo View và truyền ViewModel vào (Giao diện)
                var view = new BIMLegendCopierView(viewModel);

                view.ShowDialog();
            }
            catch (Exception ex)
            {
                TaskDialog.Show("Lỗi khởi động", $"Không thể mở Legend Copier:\n{ex.Message}");
            }
        }
    }
}