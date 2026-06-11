using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI.Events;
using BIMSheetResequencer.Models;

namespace BIMSheetResequencer.Services
{
    public class EventMonitorService
    {
        private readonly ResequenceService _resequenceService;
        private static ResequenceOptions _options;

        private static bool _resequenceScheduled = false; // Hàng đợi chờ Revit rảnh
        private static bool _isRenamingByCode = false;    // Cờ chống lặp vô hạn
        // 1. Biến lưu trạng thái Bật/Tắt (Phải có chữ public static)
        public static bool IsAutoSyncEnabled { get; set; } = false;

        // 2. Hàm Bật chạy ngầm
        public static void Start(Autodesk.Revit.ApplicationServices.Application app)
        {
            if (IsAutoSyncEnabled) return; // Tránh đăng ký 2 lần
            IsAutoSyncEnabled = true;

            // BẮT BUỘC MỞ DÒNG NÀY: Cắm tai nghe vào Revit
            app.DocumentChanged += OnDocumentChanged;
        }

        // 3. Hàm Tắt chạy ngầm
        public static void Stop(Autodesk.Revit.ApplicationServices.Application app)
        {
            if (!IsAutoSyncEnabled) return;
            IsAutoSyncEnabled = false;

            // BẮT BUỘC MỞ DÒNG NÀY: Rút tai nghe ra khỏi Revit
            app.DocumentChanged -= OnDocumentChanged;
        }
        public EventMonitorService(ResequenceService resequenceService, ResequenceOptions options)
        {
            _resequenceService = resequenceService;
            _options = options;
        }

        // Sự kiện: Bắt được khi người dùng Thêm/Xóa bản vẽ
        public static void OnDocumentChanged(object sender, DocumentChangedEventArgs e)
        {
            // 1. Kiểm tra điều kiện ngắt
            if (!_options.AutoResequence) return; // Nếu Tool đang tắt -> Bỏ qua
            if (_isRenamingByCode) return;        // Nếu Tool đang tự đổi tên -> Bỏ qua

            var doc = e.GetDocument();

            // 2. Tìm xem trong đống phần tử vừa thay đổi có cái nào là Sheet không?
            var addedIds = e.GetAddedElementIds();
            var deletedIds = e.GetDeletedElementIds(); // Xóa rồi nên không lấy được type, phải dựa vào lịch sử hoặc quét tổng

            bool hasSheetChanges = addedIds.Any(id => doc.GetElement(id) is ViewSheet);

            // Tạm thời kích hoạt nếu có phần tử bị xóa (Vì không check được class của Element đã xóa)
            if (hasSheetChanges || deletedIds.Any())
            {
                // KHÔNG THỂ gọi Transaction ở đây vì Revit cấm sửa Data khi đang trong DocumentChanged
                // Chỉ đưa vào hàng đợi
                _resequenceScheduled = true;
            }
        }

        // Sự kiện: Khi Revit rảnh rỗi (Không có lệnh nào đang chạy)
        public void OnIdling(object sender, IdlingEventArgs e)
        {
            if (!_resequenceScheduled) return;

            _resequenceScheduled = false; // Xóa hàng đợi

            var uiApp = sender as Autodesk.Revit.UI.UIApplication;
            var doc = uiApp.ActiveUIDocument.Document;

            // Lấy toàn bộ Sheet trong dự án
            var allSheets = new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSheet))
                .WhereElementIsNotElementType()
                .Select(x => x.Id)
                .ToList();

            if (!allSheets.Any()) return;

            // Kích hoạt cờ để OnDocumentChanged không bắt lại sự kiện này (Chống lặp vô hạn)
            _isRenamingByCode = true;

            try
            {
                // Chạy thuật toán tự động dồn số
                _resequenceService.Execute(doc, allSheets, _options);
            }
            finally
            {
                // Tắt cờ
                _isRenamingByCode = false;
            }
        }
    }
}