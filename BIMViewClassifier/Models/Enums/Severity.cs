using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BIMViewClassifier.Models.Enums
{
    /// <summary>
    /// Mức độ nghiêm trọng của Issue, dùng để hiển thị icon cảnh báo trên UI.
    /// </summary>
    public enum Severity
    {
        /// <summary>Lỗi nghiêm trọng (VD: Trùng tên, sai thư mục hoàn toàn)</summary>
        Error,

        /// <summary>Cảnh báo (VD: Thiếu param nhưng có fallback default)</summary>
        Warning,

        /// <summary>Thông tin (VD: View đã được rename thủ công và skip)</summary>
        Info
    }
}