using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;

namespace BIMLegendCopier.Services
{
    public class LegendPositioner
    {
        public XYZ FindNonOverlapping(XYZ basePos, Outline legendOutline, List<Viewport> existingVps, ViewSheet sheet)
        {
            // 1. ƯU TIÊN 1: Kiểm tra ngay tại tọa độ gốc (Base Position) xem có trống không
            if (NoneOverlap(legendOutline, existingVps))
            {
                return basePos; // Nếu trống, chốt tọa độ này luôn (Giữ nguyên vị trí như Sheet gốc)
            }

            // 2. SPIRAL SEARCH (Nếu bị đè, bắt đầu dò tìm xoắn ốc ra xung quanh)
            // Bước nhảy bằng 30% chiều rộng của Legend
            double stepSize = (legendOutline.MaximumPoint.X - legendOutline.MinimumPoint.X) * 0.3;
            if (stepSize <= 0.1) stepSize = 0.5; // Chống lỗi chia 0

            // 8 Hướng: Phải, Trên-Phải, Trên, Trái-Trên, Trái, Trái-Dưới, Dưới, Phải-Dưới
            XYZ[] directions = new XYZ[]
            {
                new XYZ(1, 0, 0), new XYZ(1, 1, 0), new XYZ(0, 1, 0), new XYZ(-1, 1, 0),
                new XYZ(-1, 0, 0), new XYZ(-1, -1, 0), new XYZ(0, -1, 0), new XYZ(1, -1, 0)
            };

            XYZ bestPos = null;
            double bestDistance = double.MaxValue;

            // Mở rộng bán kính dò tìm tối đa 20 vòng
            for (int radius = 1; radius <= 20; radius++)
            {
                foreach (var dir in directions)
                {
                    XYZ offset = new XYZ(dir.X * radius * stepSize, dir.Y * radius * stepSize, 0);
                    XYZ candidatePos = basePos + offset;

                    // Dịch chuyển hộp giới hạn (Outline) tới vị trí thử nghiệm
                    Outline candidateOutline = TranslateOutline(legendOutline, offset);

                    // Kiểm tra xem ở tọa độ thử nghiệm này có bị đè vào View nào không
                    if (NoneOverlap(candidateOutline, existingVps))
                    {
                        double distance = basePos.DistanceTo(candidatePos);
                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            bestPos = candidatePos; // Lưu lại vị trí tốt nhất (Gần vị trí gốc nhất)
                        }
                    }
                }

                // Nếu trong vòng bán kính hiện tại đã tìm được 1 chỗ an toàn, thoát vòng lặp ngay
                if (bestPos != null)
                {
                    return bestPos;
                }
            }

            // 3. FALLBACK: Cứu cánh cuối cùng (Nếu cả tờ giấy đã chật kín)
            // Ném Legend lên góc trên cùng bên trái của bản vẽ
            return new XYZ(0.5, 2.5, 0);
        }

        // ==========================================
        // CÁC HÀM TOÁN HỌC PHỤ TRỢ (HELPERS)
        // ==========================================
        private bool NoneOverlap(Outline testOutline, List<Viewport> viewports)
        {
            foreach (var vp in viewports)
            {
                Outline vpOutline = vp.GetBoxOutline();
                if (Intersects(testOutline, vpOutline))
                {
                    return false; // Phát hiện va chạm (Đè lên nhau)
                }
            }
            return true; // An toàn
        }

        private bool Intersects(Outline a, Outline b)
        {
            // Kiểm tra giao cắt hộp 2D (AABB Bounding Box Collision)
            return a.MinimumPoint.X < b.MaximumPoint.X &&
                   a.MaximumPoint.X > b.MinimumPoint.X &&
                   a.MinimumPoint.Y < b.MaximumPoint.Y &&
                   a.MaximumPoint.Y > b.MinimumPoint.Y;
        }

        private Outline TranslateOutline(Outline original, XYZ offset)
        {
            // Tính toán tọa độ Min/Max mới sau khi dịch chuyển
            XYZ newMin = original.MinimumPoint + offset;
            XYZ newMax = original.MaximumPoint + offset;
            return new Outline(newMin, newMax);
        }
    }
}