using Autodesk.Revit.DB;

namespace BIMSyncProSheetCopy.Models
{
    public class ViewportSnapshot
    {
        public ElementId SourceViewId { get; set; } // <-- ĐÃ THÊM DÒNG NÀY
        public string ViewName { get; set; }
        public XYZ Position { get; set; }
        public string ViewportTypeName { get; set; }
        public ViewType ViewType { get; set; }
    }
}