using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;

namespace TopoPointCopier.Utils;

public static class GeometryHelper
{
    /// <summary>
    /// Kiểm tra xem một điểm có nằm trong hoặc trên biên dạng hay không
    /// </summary>
    public static bool IsPointInsideOrOnBoundary(XYZ pt, List<XYZ> polygon, double tolerance, bool includeBoundary)
    {
        // 1. Kiểm tra điểm có nằm trên đường biên (Boundary) hay không
        for (int i = 0; i < polygon.Count; i++)
        {
            XYZ p1 = polygon[i];
            XYZ p2 = polygon[(i + 1) % polygon.Count]; // Nối điểm cuối với điểm đầu

            if (DistancePointToSegment(pt, p1, p2) <= tolerance)
            {
                return includeBoundary;
            }
        }

        // 2. Thuật toán Ray Casting để kiểm tra điểm nằm trong Polygon (chỉ xét X, Y)
        bool isInside = false;
        int j = polygon.Count - 1;

        for (int i = 0; i < polygon.Count; i++)
        {
            XYZ pi = polygon[i];
            XYZ pj = polygon[j];

            // Nếu tia nằm ngang (phát về phía +X) cắt qua đoạn thẳng
            if (((pi.Y > pt.Y) != (pj.Y > pt.Y)) &&
                (pt.X < (pj.X - pi.X) * (pt.Y - pi.Y) / (pj.Y - pi.Y) + pi.X))
            {
                isInside = !isInside;
            }
            j = i;
        }

        return isInside;
    }

    /// <summary>
    /// Tính khoảng cách vuông góc ngắn nhất từ điểm đến một đoạn thẳng (Segment)
    /// </summary>
    private static double DistancePointToSegment(XYZ pt, XYZ p1, XYZ p2)
    {
        double l2 = p1.DistanceTo(p2) * p1.DistanceTo(p2);
        if (l2 == 0.0) return pt.DistanceTo(p1); // p1 == p2

        // Tính hình chiếu của điểm lên đường thẳng chứa đoạn thẳng
        double t = Math.Max(0, Math.Min(1, DotProduct2D(pt - p1, p2 - p1) / l2));

        XYZ projection = p1 + (p2 - p1) * t;

        // Khoảng cách 2D (bỏ qua trục Z)
        return Math.Sqrt(Math.Pow(pt.X - projection.X, 2) + Math.Pow(pt.Y - projection.Y, 2));
    }

    private static double DotProduct2D(XYZ a, XYZ b)
    {
        return (a.X * b.X) + (a.Y * b.Y);
    }
}