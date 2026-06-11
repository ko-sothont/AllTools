using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;
using BIMFilterSyncService.Services;
using BIMFilterSyncService.ViewModels;
using BIMFilterSyncService.Views;
using Nice3point.Revit.Toolkit.External;
using System;

namespace BIMFilterSyncService.Commands
{
    [UsedImplicitly]
    [Transaction(TransactionMode.Manual)]
    public class StartupCommand : ExternalCommand
    {
        public override void Execute()
        {
            try
            {
                // Truyền dữ liệu thủ công: Service -> ViewModel -> View
                var syncService = new FilterSyncService();
                var viewModel = new BIMFilterSyncServiceViewModel(syncService);
                var view = new BIMFilterSyncServiceView(viewModel);

                view.ShowDialog();
            }
            catch (Exception ex)
            {
                TaskDialog.Show("Lỗi Khởi Động", $"Không thể mở công cụ:\n{ex.Message}");
            }
        }
    }
}