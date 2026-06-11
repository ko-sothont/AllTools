using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System.Collections.Generic;
using System.Linq;

namespace BIMTreeManager.Core.Events
{
    public static class SelectElementEvent
    {
        public static void Execute(UIApplication uiapp, List<ElementId> elementIds, bool zoom = true, bool isolate = false)
        {
            UIDocument uidoc = uiapp.ActiveUIDocument;
            Document doc = uidoc?.Document;

            if (uidoc == null || doc == null || elementIds == null || !elementIds.Any()) return;

            // 1. Chọn Element (Select)
            uidoc.Selection.SetElementIds(elementIds);
            uidoc.RefreshActiveView();
            //// 2. Zoom tới Element
            //if (zoom)
            //{
            //    uidoc.ShowElements(elementIds);
            //}

            // 3. Cô lập Element (Isolate)
            if (isolate)
            {
                View activeView = doc.ActiveView;
                if (activeView != null)
                {
                    using (Transaction t = new Transaction(doc, "Isolate Elements"))
                    {
                        t.Start();
                        try
                        {
                            activeView.IsolateElementsTemporary(elementIds);
                        }
                        catch
                        {
                            // Bỏ qua nếu View không hỗ trợ
                        }
                        t.Commit();
                    }
                }
            }
        
            else if (uidoc != null)
            {
                // Nếu chọn rỗng thì clear selection
                uidoc.Selection.SetElementIds(new List<ElementId>());
            }
        }
    }
}