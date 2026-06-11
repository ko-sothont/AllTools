using System.Linq;
using Autodesk.Revit.DB;

namespace BIMSyncPro.Utils
{
    public static class RevitApiUtils
    {
        /// <summary>
        /// Lấy tọa độ trọng tâm (Center Point) của một Viewport
        /// </summary>
        public static XYZ GetViewportCenter(Viewport viewport)
        {
            Outline box = viewport.GetBoxOutline();

            // Sử dụng MinimumPoint và MaximumPoint chuẩn của Revit API
            double xCenter = (box.MaximumPoint.X + box.MinimumPoint.X) / 2.0;
            double yCenter = (box.MaximumPoint.Y + box.MinimumPoint.Y) / 2.0;

            return new XYZ(xCenter, yCenter, 0);
        }

        /// <summary>
        /// Lấy ID của TitleBlock mặc định (đầu tiên) trong dự án
        /// </summary>
        public static ElementId GetDefaultTitleBlockId(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(FamilySymbol))
                .OfCategory(BuiltInCategory.OST_TitleBlocks)
                .WhereElementIsElementType()
                .FirstElementId();
        }

        /// <summary>
        /// Gán giá trị an toàn cho một Parameter (Bỏ qua nếu ReadOnly hoặc Null)
        /// </summary>
        public static void SetParameterSafe(Element element, string paramName, string value)
        {
            Parameter param = element.LookupParameter(paramName);
            if (param != null && !param.IsReadOnly)
            {
                param.Set(value);
            }
        }
    }
}