using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using BIMSheetResequencer.Models;

namespace BIMSheetResequencer.Services
{
    public class ResequenceService
    {
        private readonly SheetNumberParser _parser;

        public ResequenceService(SheetNumberParser parser)
        {
            _parser = parser;
        }

        public Dictionary<ElementId, string> Execute(Document doc, List<ElementId> sheetIds, ResequenceOptions options)
        {
            var renameMap = new Dictionary<ElementId, string>();

            var parsedSheets = sheetIds
              .Select(id => (Id: id, Sheet: doc.GetElement(id) as ViewSheet))
              .Where(x => x.Sheet != null)
              .Select(x => (x.Id, x.Sheet, Parsed: _parser.Parse(x.Sheet.SheetNumber)))
              .Where(x => x.Parsed.Number.HasValue)
              .ToList();

            // 2. Gom nhóm siêu mượt
            var groups = options.PreservePrefix
                ? parsedSheets.GroupBy(x => x.Parsed.Prefix + x.Parsed.Suffix)
                : parsedSheets.GroupBy(x => "All");

            // 3. Tính toán tên mới (Chưa ghi vào Revit)
            foreach (var group in groups)
            {
                var sortedSheets = group.OrderBy(x => x.Parsed.Number).ToList();
                int currentNumber = options.StartNumber;

                foreach (var item in sortedSheets)
                {
                    string newNumber = item.Parsed.Format(currentNumber);

                    if (item.Sheet.SheetNumber != newNumber)
                    {
                        renameMap[item.Id] = newNumber;
                    }
                    currentNumber += options.Step;
                }
            }

            if (!renameMap.Any()) return renameMap;

            var allSheetsInProject = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_Sheets)
                .WhereElementIsNotElementType()
                .Cast<ViewSheet>()
                .ToList();

            // 2. Lọc ra danh sách các Số hiệu của những tờ bản vẽ "Không được chọn" (Nằm ngoài vùng an toàn)
            var unchangedSheetNumbers = allSheetsInProject
                .Where(s => !renameMap.ContainsKey(s.Id))
                .Select(s => s.SheetNumber)
                .ToHashSet(); // Dùng HashSet để tìm kiếm siêu tốc

            // 3. Quét xem có Số hiệu dự kiến nào vô tình đạp trúng bãi mìn của những tờ bản vẽ kia không?
            var conflictNumber = renameMap.Values.FirstOrDefault(newNum => unchangedSheetNumbers.Contains(newNum));

            if (conflictNumber != null)
            {
                // NẾU CÓ TRÙNG -> QUĂNG LỖI HỦY LỆNH NGAY LẬP TỨC (Chưa kịp sinh ra __TEMP_)
                throw new Exception($"Số hiệu '{conflictNumber}' đang được sử dụng bởi một bản vẽ khác ngoài vùng chọn.\nLệnh đã bị chặn lại để bảo vệ an toàn dữ liệu!");
            }

            // 4. THỰC THI (2-PASS RENAME)
            using (TransactionGroup tg = new TransactionGroup(doc, "BIMSync: Sheet Resequence"))
            {
                tg.Start();
                try
                {
                    var tempMap = new Dictionary<ElementId, string>();

                    // PASS 1: Đổi tên thành __TEMP
                    using (Transaction t1 = new Transaction(doc, "Pass 1: Temp Rename"))
                    {
                        t1.Start();
                        foreach (var id in renameMap.Keys)
                        {
                            var sheet = doc.GetElement(id) as ViewSheet;
                            string tempName = $"__TEMP_{Guid.NewGuid():N}";
                            sheet.SheetNumber = tempName;
                            tempMap[id] = tempName;
                        }
                        t1.Commit();
                    }

                    // PASS 2: Đổi từ __TEMP sang Tên thật
                    using (Transaction t2 = new Transaction(doc, "Pass 2: Final Rename"))
                    {
                        t2.Start();
                        foreach (var kvp in renameMap)
                        {
                            var sheet = doc.GetElement(kvp.Key) as ViewSheet;
                            sheet.SheetNumber = kvp.Value;
                        }
                        t2.Commit();
                    }

                    // Nếu cả 2 Pass đều thành công rực rỡ thì gộp lệnh lại
                    tg.Assimilate();
                }
                catch (Exception ex)
                {
                    // NẾU PASS 2 BỊ LỖI TRÙNG TÊN -> TỰ ĐỘNG HỦY LỆNH (Trở về như cũ)
                    tg.RollBack();
                    throw new Exception("Quá trình dồn số bị hủy vì phát hiện trùng lặp số hiệu với bản vẽ khác. \nChi tiết lỗi: " + ex.Message);
                }
            }
            return renameMap;
        }
    }
}