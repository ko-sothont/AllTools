using Autodesk.Revit.DB;

namespace BIMViewClassifier.Utils
{
    public static class ViewExtensions
    {
        public static string GetScopeBoxName(this View view)
        {
            var scopeBoxParam = view.get_Parameter(BuiltInParameter.VIEWER_VOLUME_OF_INTEREST_CROP);
            if (scopeBoxParam != null && scopeBoxParam.AsElementId() != ElementId.InvalidElementId)
            {
                var sb = view.Document.GetElement(scopeBoxParam.AsElementId());
                return sb?.Name;
            }
            return null;
        }

        public static string GetLevelShortName(this Level level)
        {
            if (level == null) return string.Empty;
            // Ví dụ logic: "Level 1" -> "L1"
            return level.Name.Replace("Level ", "L").Replace("Tầng ", "T");
        }
    }
}