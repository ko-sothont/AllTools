using System.Linq;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Nice3point.Revit.Toolkit.External;

namespace BIMSyncPro.Commands
{
    [Transaction(TransactionMode.Manual)]
    public class SyncLegendCommand : ExternalCommand
    {
        public override void Execute()
        {
            Document doc = Document;

            var selection = UiDocument.Selection.GetElementIds();
            if (!selection.Any())
            {
                TaskDialog.Show("Thông báo", "Vui lòng chọn 1 Legend trên Sheet để làm mẫu!");
                return;
            }

            Viewport sourceViewport = doc.GetElement(selection.First()) as Viewport;
            if (sourceViewport == null) return;

            View legendView = doc.GetElement(sourceViewport.ViewId) as View;
            if (legendView.ViewType != ViewType.Legend)
            {
                TaskDialog.Show("Lỗi", "Đối tượng được chọn không phải là Legend!");
                return;
            }

            XYZ centerPoint = sourceViewport.GetBoxCenter();

            var targetSheets = new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSheet))
                .Cast<ViewSheet>()
                .Where(s => s.Id != doc.ActiveView.Id)
                .ToList();

            using (Transaction t = new Transaction(doc, "Sync Legends"))
            {
                t.Start();
                int count = 0;
                foreach (var sheet in targetSheets)
                {
                    bool alreadyHasLegend = new FilteredElementCollector(doc, sheet.Id)
                        .OfClass(typeof(Viewport))
                        .Cast<Viewport>()
                        .Any(vp => vp.ViewId == legendView.Id);

                    if (!alreadyHasLegend)
                    {
                        try
                        {
                            Viewport.Create(doc, sheet.Id, legendView.Id, centerPoint);
                            count++;
                        }
                        catch { /* Bỏ qua nếu có lỗi cục bộ trên 1 sheet */ }
                    }
                }
                t.Commit();
                TaskDialog.Show("Thành công", $"Đã copy Legend sang {count} Sheets ở cùng vị trí!");
            }
        }
    }
}