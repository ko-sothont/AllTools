using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Nice3point.Revit.Toolkit.External;
using SteelVisibility.Models;

namespace SteelVisibility.Commands
{
    [Transaction(TransactionMode.Manual)]
    public class StartupCommand : ExternalCommand
    {
        public override void Execute()
        {
            var uidoc = UiApplication.ActiveUIDocument;
            var doc = uidoc.Document;
            var activeView = doc.ActiveView;

            // Lấy danh sách các đối tượng đang được chọn sẵn trên màn hình
            var selectedIds = uidoc.Selection.GetElementIds();

            var model = new SteelVisibilityModel();

            if (selectedIds.Count > 0)
            {
                // TRƯỜNG HỢP 1: Có chọn đối tượng -> Xử lý riêng cho đối tượng đó
                model.ApplyToPreSelection(doc, activeView, selectedIds);
            }
            else
            {
                // TRƯỜNG HỢP 2: Không chọn gì cả -> Tự động chạy cho toàn bộ View
                model.ApplyToAllInView(doc, activeView);
            }
        }
    }
}