using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System.Collections.Generic;
using System.Linq;

namespace BIMTreeManager.Core
{
    public static class RevitApi
    {
        /// <summary>
        /// Lọc ra các Element thực sự hiển thị trong Model (loại bỏ các rác, hidden elements, line...)
        /// </summary>
        public static IList<Element> GetModelElements(Document doc)
        {
            return new FilteredElementCollector(doc)
                .WhereElementIsNotElementType()
                .WhereElementIsViewIndependent() // Chỉ lấy các đối tượng 3D
                .Where(e => e.Category != null && e.Category.HasMaterialQuantities) // Tiêu chí lọc model element cơ bản
                .ToList();
        }

        /// <summary>
        /// Hỗ trợ tìm kiếm Type Element từ Instance
        /// </summary>
        public static Element GetElementType(this Element instance)
        {
            Document doc = instance.Document;
            ElementId typeId = instance.GetTypeId();

            if (typeId != ElementId.InvalidElementId)
            {
                return doc.GetElement(typeId);
            }
            return null;
        }
    }
}