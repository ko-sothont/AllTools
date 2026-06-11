using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BIMSheetBuilder.Models
{
    public enum GroupByRule
    {
        Level,          // Gộp theo Tầng (Level)
        Zone,           // Gộp theo Phân khu (Zone)
        Discipline,     // Gộp theo Bộ môn (Kiến trúc, Kết cấu...)
        None            // Không gộp, mỗi View 1 Sheet
    }

    public enum PlacementLayout
    {
        SingleView,     // 1 View nằm giữa 1 Sheet
        GridLayout      // Nhiều View xếp theo dạng lưới trên 1 Sheet
    }
}
