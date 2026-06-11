using System.Collections.Generic;

namespace BIMSyncProSheetCopy.Models
{
    public class SheetSnapshot
    {
        public int Id { get; set; }
        public string SheetNumber { get; set; }
        public string SheetName { get; set; }
        public string TitleBlockFamilyName { get; set; }
        public string TitleBlockTypeName { get; set; }
        public string SheetTypeName { get; set; }
        public List<ViewportSnapshot> Viewports { get; set; } = new List<ViewportSnapshot>();
        public Dictionary<string, string> Parameters { get; set; } = new Dictionary<string, string>();

        // Lưu số thứ tự (Sequence) thay vì lưu chữ để chống lỗi font
        public List<int> RevisionSequences { get; set; } = new List<int>();
    }
}