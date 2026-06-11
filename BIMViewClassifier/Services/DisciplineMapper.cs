using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;

namespace BIMViewClassifier.Services
{
    /// <summary>
    /// Helper map Discipline của Revit với các chuỗi chuẩn.
    /// Có thể dùng static để gọi trực tiếp ở mọi nơi.
    /// </summary>
    public static class DisciplineMapper
    {
        private static readonly Dictionary<string, int> Mapping = new Dictionary<string, int>
        {
            { "Architectural", 1 },
            { "Structural", 2 },
            { "Mechanical", 4 },
            { "Electrical", 8 },
            { "Plumbing", 16 },
            { "Coordination", 4095 } // Bitwise OR of all
        };

        public static string ToString(ViewDiscipline discipline)
        {
            int disciplineInt = (int)discipline;
            if (disciplineInt == 4095) return "Coordination";

            var matched = Mapping.FirstOrDefault(pair => pair.Value == disciplineInt);
            return matched.Key ?? "Unknown";
        }

        public static ViewDiscipline FromString(string name)
        {
            if (string.IsNullOrEmpty(name)) return ViewDiscipline.Architectural; // Default fallback
            if (name == "Coordination") return ViewDiscipline.Coordination;

            if (Mapping.TryGetValue(name, out int val))
            {
                return (ViewDiscipline)val;
            }

            return ViewDiscipline.Architectural;
        }
    }
}