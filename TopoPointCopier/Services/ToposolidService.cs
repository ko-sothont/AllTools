#if REVIT2024_OR_GREATER
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;

namespace TopoPointCopier.Services;

public class ToposolidService : ITopoService
{
    public IList<XYZ> GetPoints(Element topo)
    {
        var toposolid = (Toposolid)topo;
        var editor = toposolid.GetSlabShapeEditor();

        // Lấy tọa độ của tất cả các đỉnh
        return editor.SlabShapeVertices.Cast<SlabShapeVertex>().Select(v => v.Position).ToList();
    }

    public List<XYZ> GetBoundaryPolygon(Element topo)
    {
        var toposolid = (Toposolid)topo;
        var polygon = new List<XYZ>();

        // Lấy Sketch chứa đường bao của Toposolid
        Sketch sketch = topo.Document.GetElement(toposolid.SketchId) as Sketch;
        if (sketch != null && sketch.Profile.Size > 0)
        {
            // Lấy vòng lặp (CurveLoop) ngoài cùng
            CurveArray outerLoop = sketch.Profile.get_Item(0);
            foreach (Curve curve in outerLoop)
            {
                // Lấy điểm đầu của mỗi đoạn cong/thẳng để tạo thành đa giác
                polygon.Add(curve.GetEndPoint(0));
            }
        }
        return polygon;
    }

    public void AddPointsToTopo(Element targetTopo, IList<XYZ> pointsToAdd, Document doc)
    {
        if (pointsToAdd.Count == 0) return;

        var toposolid = (Toposolid)targetTopo;
        var editor = toposolid.GetSlabShapeEditor();

        using (Transaction t = new Transaction(doc, "Sao chép điểm Topo"))
        {
            t.Start();
            editor.Enable(); // Bật chế độ sửa điểm

            foreach (var pt in pointsToAdd)
            {
                // SỬA Ở ĐÂY: Dùng DrawPoint thay vì AddPoint
                editor.DrawPoint(pt);
            }

            t.Commit();
        }
    }
}
#endif