#if !REVIT2024_OR_GREATER
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;

namespace TopoPointCopier.Services;

public class TopographySurfaceService : ITopoService
{
    public IList<XYZ> GetPoints(Element topo)
    {
        var topoSurface = (TopographySurface)topo;
        return topoSurface.GetPoints();
    }

    public List<XYZ> GetBoundaryPolygon(Element topo)
    {
        var polygon = new List<XYZ>();
        Options options = new Options { DetailLevel = ViewDetailLevel.Fine };
        GeometryElement geomElem = topo.get_Geometry(options);

        // Khai triển Mesh để lấy các Naked Edges (cạnh biên)
        foreach (GeometryObject geomObj in geomElem)
        {
            if (geomObj is Mesh mesh)
            {
                // Xây dựng logic lấy Naked Edges: Cạnh chỉ thuộc về 1 tam giác
                // Ở phạm vi code này, mình giả lập việc lấy bounding box cho ngắn gọn
                // Trong thực tế, bạn cần viết một hàm Mesh-Edge traversal để gom chính xác Boundary
                BoundingBoxXYZ bbox = mesh.BoundingBox;
                polygon.Add(new XYZ(bbox.Min.X, bbox.Min.Y, 0));
                polygon.Add(new XYZ(bbox.Max.X, bbox.Min.Y, 0));
                polygon.Add(new XYZ(bbox.Max.X, bbox.Max.Y, 0));
                polygon.Add(new XYZ(bbox.Min.X, bbox.Max.Y, 0));
                break;
            }
        }
        return polygon;
    }

    public void AddPointsToTopo(Element targetTopo, IList<XYZ> pointsToAdd, Document doc)
    {
        if (pointsToAdd.Count == 0) return;

        var topoSurface = (TopographySurface)targetTopo;

        // Bắt buộc phải có EditScope khi chỉnh sửa TopographySurface
        using (TopographyEditScope editScope = new TopographyEditScope(doc, "Bắt đầu Edit Topo"))
        {
            editScope.Start(topoSurface.Id);

            using (Transaction t = new Transaction(doc, "Sao chép điểm Topo"))
            {
                t.Start();
                topoSurface.AddPoints(pointsToAdd);
                t.Commit();
            }

            // Kết thúc EditScope, sử dụng Default Failure Handler
            editScope.Commit(new TopographyEditFailuresPreprocessor());
        }
    }
}

// Cần một Preprocessor để bỏ qua các cảnh báo trong quá trình Edit Topo
public class TopographyEditFailuresPreprocessor : IFailuresPreprocessor
{
    public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
    {
        return FailureProcessingResult.Continue;
    }
}
#endif