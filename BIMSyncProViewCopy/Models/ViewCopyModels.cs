using System.Collections.Generic;
using Autodesk.Revit.DB;

namespace BIMSyncProViewCopy.Models
{
    public class ViewSnapshot
    {
        public ElementId Id { get; set; }
        public string Name { get; set; }
        public ViewType ViewType { get; set; }
        public int Scale { get; set; }
        public int DetailLevel { get; set; }
        public int Discipline { get; set; }
        public string LevelName { get; set; }
        public string TemplateName { get; set; }
        public string ScopeBoxName { get; set; }
        public List<string> AppliedFilters { get; set; } = new List<string>();
        public Dictionary<string, string> Parameters { get; set; } = new Dictionary<string, string>();
    }

    public enum ResolutionAction { Overwrite, Skip, Rename, Merge }

    public class ConflictItem
    {
        public string SourceName { get; set; }
        public string TargetName { get; set; }
        public string DiffSummary { get; set; }
        public ResolutionAction SuggestedAction { get; set; }
    }
}