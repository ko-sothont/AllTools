using Autodesk.Revit.DB;

namespace TypeDistributor.Core;

public static class LayoutEngine
{
    /// <summary>
    /// Tính toán tọa độ đặt Family Instance theo dạng lưới
    /// </summary>
    public static XYZ GetPosition(int index, double spacingX, double spacingY, int columns, XYZ startPoint)
    {
        // Tránh lỗi chia cho 0 nếu người dùng nhập sai số cột
        if (columns <= 0) columns = 1;

        int row = index / columns;
        int col = index % columns;

        double x = startPoint.X + (col * spacingX);
        double y = startPoint.Y + (row * spacingY);

        return new XYZ(x, y, startPoint.Z);
    }
}