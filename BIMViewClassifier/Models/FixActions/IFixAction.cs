using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.DB;

namespace BIMViewClassifier.Models.FixActions
{
    /// <summary>
    /// Interface cho mẫu thiết kế Command Pattern.
    /// Đóng gói các hành động sửa lỗi để thực thi hàng loạt sau khi user xác nhận.
    /// </summary>
    public interface IFixAction
    {
        /// <summary>
        /// Thực thi hành động sửa lỗi trên Revit Document. 
        /// Phương thức này phải được gọi bên trong một Transaction đang mở.
        /// </summary>
        void Execute(Document doc);

        /// <summary>
        /// Chuỗi mô tả hành động (dùng để log hoặc hiển thị).
        /// </summary>
        string Description();
    }
}