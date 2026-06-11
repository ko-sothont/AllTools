using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using BIMLegendCopier.Models;

namespace BIMLegendCopier.Services
{
    public class LegendCopierService
    {
        private readonly LegendPositioner _positioner;

        // Tiêm thuật toán toán học vào thông qua Constructor
        public LegendCopierService(LegendPositioner positioner)
        {
            _positioner = positioner;
        }

        public List<CopyResultModel> ExecuteCopy(Document doc, ElementId legendViewId, ElementId referenceSheetId, List<SheetItemModel> targetSheets)
        {
            var results = new List<CopyResultModel>();
            XYZ basePosition = new XYZ(1.5, 1.0, 0); // Vị trí mặc định ở giữa tờ giấy
            Outline legendOutline = null;

            // =========================================================
            // PHASE 1: LẤY VỊ TRÍ CHUẨN TỪ BẢN VẼ GỐC (REFERENCE SHEET)
            // =========================================================
            if (referenceSheetId != null && referenceSheetId != ElementId.InvalidElementId)
            {
                var refSheet = doc.GetElement(referenceSheetId) as ViewSheet;
                if (refSheet != null)
                {
                    // Quét tìm cái Viewport chứa Legend trên Sheet chuẩn
                    var existingVpId = refSheet.GetAllViewports().FirstOrDefault(id =>
                    {
                        var vp = doc.GetElement(id) as Viewport;
                        return vp != null && vp.ViewId == legendViewId;
                    });

                    if (existingVpId != null)
                    {
                        // Nếu tìm thấy, trích xuất Tọa độ tâm và Hộp giới hạn
                        var existingVp = doc.GetElement(existingVpId) as Viewport;
                        basePosition = existingVp.GetBoxCenter();
                        legendOutline = existingVp.GetBoxOutline();
                    }
                }
            }

            // =========================================================
            // PHASE 2: THỰC THI PASTE LÊN CÁC SHEET ĐÍCH
            // =========================================================
            using (TransactionGroup tg = new TransactionGroup(doc, "BIMSync: Batch Copy Legends"))
            {
                tg.Start();

                foreach (var sheetModel in targetSheets.Where(s => s.IsSelected))
                {
                    var sheet = doc.GetElement(sheetModel.SheetId) as ViewSheet;
                    if (sheet == null) continue;

                    var result = new CopyResultModel
                    {
                        SheetNumber = sheet.SheetNumber,
                        SheetName = sheet.Name
                    };

                    // Kiểm tra xem Legend này đã bị ai đó kéo thả vào Sheet đích từ trước chưa
                    bool isAlreadyPlaced = sheet.GetAllViewports().Any(id =>
                    {
                        var vp = doc.GetElement(id) as Viewport;
                        return vp != null && vp.ViewId == legendViewId;
                    });

                    if (isAlreadyPlaced)
                    {
                        result.Status = "Bỏ qua";
                        result.Message = "Legend đã tồn tại sẵn trên bản vẽ.";
                        results.Add(result);
                        continue;
                    }

                    // Nếu chưa có, tiến hành Copy
                    using (Transaction t = new Transaction(doc, $"Copy Legend to {sheet.SheetNumber}"))
                    {
                        t.Start();
                        try
                        {
                            // Lấy danh sách các Viewport (Mặt bằng/Mặt cắt) hiện có trên Sheet đích để làm chướng ngại vật
                            var existingViewports = sheet.GetAllViewports()
                                .Select(id => doc.GetElement(id) as Viewport)
                                .ToList();

                            XYZ finalPosition = basePosition;

                            // Chạy thuật toán Spiral Search để tìm chỗ né chướng ngại vật (nếu bị trùng vị trí)
                            if (legendOutline != null)
                            {
                                finalPosition = _positioner.FindNonOverlapping(basePosition, legendOutline, existingViewports, sheet);
                            }

                            // Tạo Legend trên Sheet mới
                            Viewport newVp = Viewport.Create(doc, sheet.Id, legendViewId, finalPosition);

                            // Khóa cứng tọa độ lại
                            newVp.SetBoxCenter(finalPosition);

                            result.Status = "Thành công";
                            result.Message = "Đã dán Legend vào bản vẽ.";
                            t.Commit();
                        }
                        catch (Exception ex)
                        {
                            result.Status = "Lỗi";
                            result.Message = ex.Message;
                            t.RollBack();
                        }
                    }
                    results.Add(result);
                }

                // Gộp tất cả các lệnh copy trên nhiều sheet thành 1 lệnh Undo duy nhất trên Revit
                tg.Assimilate();
            }

            return results;
        }
    }
}