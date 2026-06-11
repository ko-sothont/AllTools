using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using System.Collections.Generic;
using System.Linq;

namespace SteelVisibility.Core
{
    public static class RevitFilters
    {
        // Lấy danh sách cốt thép trong View
        public static List<Element> GetRebars(Document doc, View view)
        {
            return new FilteredElementCollector(doc, view.Id)
                .OfCategory(BuiltInCategory.OST_Rebar)
                .WhereElementIsNotElementType()
                .ToList();
        }

        // Lấy danh sách các cấu kiện bê tông trong View
        public static List<Element> GetConcreteElements(Document doc, View view)
        {
            var categories = new List<BuiltInCategory>
            {
                BuiltInCategory.OST_StructuralColumns,
                BuiltInCategory.OST_StructuralFraming,
                BuiltInCategory.OST_StructuralFoundation,
                BuiltInCategory.OST_Walls,
                BuiltInCategory.OST_Floors
            };

            ElementMulticategoryFilter filter = new ElementMulticategoryFilter(categories);
            return new FilteredElementCollector(doc, view.Id)
                .WherePasses(filter)
                .WhereElementIsNotElementType()
                .ToList();
        }
    }
}