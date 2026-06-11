namespace TopoPointCopier.Models;

public class PointData
{
    public double X { get; set; }
    public double Y { get; set; }
    public double Z { get; set; }

    public PointData(double x, double y, double z)
    {
        X = x;
        Y = y;
        Z = z;
    }

    // Tiện ích chuyển đổi sang XYZ của Revit nếu cần
    public Autodesk.Revit.DB.XYZ ToXyz()
    {
        return new Autodesk.Revit.DB.XYZ(X, Y, Z);
    }
}