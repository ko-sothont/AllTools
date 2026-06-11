using System;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Nice3point.Revit.Toolkit.External;
using Nice3point.Revit.Toolkit.External.Handlers; // <--- Thêm thư viện này
using TopoPointCopier.Models;
using TopoPointCopier.ViewModels;
using TopoPointCopier.Views;

namespace TopoPointCopier.Commands;

[Transaction(TransactionMode.Manual)]
public class StartupCommand : ExternalCommand
{
    public override void Execute()
    {
        try
        {
            // 1. Khởi tạo bộ xử lý sự kiện (Chìa khóa để chạy API từ giao diện Modeless)
            var handler = new ActionEventHandler();

            var settings = new TopoSettings();

            // 2. Truyền handler vào ViewModel
            var viewModel = new TopoPointCopierViewModel(UiDocument, settings, handler);

            var view = new TopoPointCopierView(viewModel);

            // 3. SỬ DỤNG SHOW() THAY VÌ SHOWDIALOG()
            view.Show();
        }
        catch (Exception ex)
        {
            Autodesk.Revit.UI.TaskDialog.Show("Lỗi", $"Đã xảy ra lỗi:\n{ex.Message}");
        }
    }
}