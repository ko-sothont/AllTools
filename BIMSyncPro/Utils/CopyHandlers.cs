using Autodesk.Revit.DB;

namespace BIMSyncPro.Utils
{
    /// <summary>
    /// Kịch bản 1: Xử lý Ghi đè / Bỏ qua (Overwrite / Skip)
    /// Khi phát hiện trùng tên (Ví dụ: File B đã có sẵn View Template "Mặt bằng chuẩn"), 
    /// Revit sẽ sử dụng luôn phần tử của File B và không tạo thêm bản sao (không tạo ra "Mặt bằng chuẩn 1").
    /// </summary>
    public class UseDestinationHandler : IDuplicateTypeNamesHandler
    {
        public DuplicateTypeAction OnDuplicateTypeNamesFound(DuplicateTypeNamesHandlerArgs args)
        {
            // Trả về hành động: Sử dụng loại của file đích (Destination)
            return DuplicateTypeAction.UseDestinationTypes;
        }
    }

    /// <summary>
    /// Kịch bản 2: Hủy bỏ (Abort)
    /// Khi phát hiện trùng tên, lập tức dừng toàn bộ lệnh Copy và không sao chép bất cứ thứ gì nữa.
    /// Thường dùng cho các trường hợp sao chép nghiêm ngặt cần báo lỗi cho người dùng.
    /// </summary>
    public class AbortCopyHandler : IDuplicateTypeNamesHandler
    {
        public DuplicateTypeAction OnDuplicateTypeNamesFound(DuplicateTypeNamesHandlerArgs args)
        {
            // Trả về hành động: Hủy bỏ quá trình Copy
            return DuplicateTypeAction.Abort;
        }
    }
}