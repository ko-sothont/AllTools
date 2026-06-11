using System;
using System.Linq;
using Autodesk.Revit.DB;

namespace BIMSyncPro.Utils
{
    public class SheetNumberUpdater : IUpdater
    {
        private static UpdaterId _updaterId;

        public SheetNumberUpdater(AddInId addInId)
        {
            _updaterId = new UpdaterId(addInId, new Guid("B2222222-3333-4444-5555-666666666666"));
        }

        public void Execute(UpdaterData data)
        {
            Document doc = data.GetDocument();

            // Nếu có Sheet bị xóa, chúng ta sẽ bắt trigger này để update các Sheet còn lại
            if (data.GetDeletedElementIds().Any())
            {
                // Vô hiệu hóa Trigger tạm thời để tránh lặp vòng (nếu cập nhật chính Sheet)
                // Lấy toàn bộ Sheet hiện tại sắp xếp theo tên hoặc số
                var remainingSheets = new FilteredElementCollector(doc)
                    .OfClass(typeof(ViewSheet))
                    .Cast<ViewSheet>()
                    .Where(s => s.SheetNumber.StartsWith("A-")) // Giả sử chỉ update tập bản vẽ Kiến trúc
                    .OrderBy(s => s.SheetNumber)
                    .ToList();

                int counter = 101; // STT bắt đầu lại
                foreach (var sheet in remainingSheets)
                {
                    string newNumber = $"A-{counter}";
                    if (sheet.SheetNumber != newNumber)
                    {
                        try
                        {
                            // Đổi số tạm thời để tránh trùng lặp trong bộ nhớ
                            sheet.SheetNumber = $"Temp_{counter}";
                            sheet.SheetNumber = newNumber;
                        }
                        catch { /* Xử lý các sheet bị khóa */ }
                    }
                    counter++;
                }
            }
        }

        public string GetAdditionalInformation() => "Maintains sequential sheet numbering.";
        public ChangePriority GetChangePriority() => ChangePriority.Views;
        public UpdaterId GetUpdaterId() => _updaterId;
        public string GetUpdaterName() => "BIMSync Sheet Numbering Updater";
    }
}