using System.Collections.Generic;

namespace BIMViewClassifier.Models
{
    public class ClassificationRules
    {
        public Dictionary<string, ViewTypeRule> Rules { get; set; } = new Dictionary<string, ViewTypeRule>();
        public Dictionary<string, string> DisciplineMapping { get; set; } = new Dictionary<string, string>();
    }

    public class ViewTypeRule
    {
        public string NamingPattern { get; set; }
        public string Discipline { get; set; }
        public List<string> BrowserFolders { get; set; } = new List<string>();
    }
}