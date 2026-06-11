using System.Collections.Generic;
using Autodesk.Revit.DB;

namespace TopoPointCopier.Services;

public interface ITopoService
{
    // Lấy toàn bộ điểm từ Topo nguồn
    IList<XYZ> GetPoints(Element topo);

    // Lấy danh sách điểm tạo thành đa giác khép kín (Boundary XY) của Topo đích
    List<XYZ> GetBoundaryPolygon(Element topo);

    // Thêm các điểm đã lọc vào Topo đích
    void AddPointsToTopo(Element targetTopo, IList<XYZ> pointsToAdd, Document doc);
}