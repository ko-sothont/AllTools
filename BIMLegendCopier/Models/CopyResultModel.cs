using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BIMLegendCopier.Models
{
    public class CopyResultModel
    {
        public string SheetNumber { get; set; }
        public string SheetName { get; set; }

        // Ví dụ: "Thành công", "Đã tồn tại", "Hết chỗ trống"...
        public string Status { get; set; }

        public string Message { get; set; }
    }
}
