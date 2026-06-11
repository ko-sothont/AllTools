using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;

namespace BIMTreeManager.Commands
{
    [Transaction(TransactionMode.Manual)]
    public class StartupCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                // Kiểm tra xem biến MainVM đã được khởi tạo chưa
                if (BIMTreeManager.Application.MainVM == null)
                {
                    TaskDialog.Show("Kiểm tra lỗi", "Lỗi: Biến MainVM đang bị rỗng (null). Xin hãy kiểm tra lại file Application.cs xem biến MainVM đã được gán dữ liệu trong hàm OnStartup chưa.");
                    return Result.Failed;
                }

                // 1. Truyền context của Revit vào ViewModel
                BIMTreeManager.Application.MainVM.Initialize(commandData.Application);

                // 2. Tự động kích hoạt lệnh Refresh (Cần kiểm tra null trước khi chạy)
                if (BIMTreeManager.Application.MainVM.RefreshCommand != null &&
                    BIMTreeManager.Application.MainVM.RefreshCommand.CanExecute(null))
                {
                    BIMTreeManager.Application.MainVM.RefreshCommand.Execute(null);
                }

                // 3. Hiển thị bảng
                DockablePaneId dpid = new DockablePaneId(BIMTreeManager.Application.PaneId);
                DockablePane pane = commandData.Application.GetDockablePane(dpid);

                if (pane != null)
                {
                    pane.Show();
                }
                else
                {
                    TaskDialog.Show("Kiểm tra lỗi", "Revit không tìm thấy Dockable Pane nào với ID này.");
                }

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                // BẢN NÂNG CẤP: In ra chính xác dòng code nào đang gây lỗi
                TaskDialog.Show("Lỗi Mở Bảng", $"Message: {ex.Message}\n\nStackTrace (Vị trí lỗi):\n{ex.StackTrace}");
                return Result.Failed;
            }
        }
    }
}