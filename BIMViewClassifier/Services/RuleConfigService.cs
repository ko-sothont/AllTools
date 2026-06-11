using System.Collections.Generic;
using BIMViewClassifier.Models;
using BIMViewClassifier.Services.Interfaces;

namespace BIMViewClassifier.Services
{
    public class RuleConfigService : IRuleConfigService
    {
        public ClassificationRules LoadRules(string filePath = null)
        {
            var rules = new ClassificationRules();

            rules.DisciplineMapping = new Dictionary<string, string>
            {
                { "A", "Architectural" }, { "S", "Structural" }, { "M", "Mechanical" },
                { "E", "Electrical" }, { "P", "Plumbing" }, { "C", "Coordination" }
            };

            rules.Rules.Add("FloorPlan", new ViewTypeRule { NamingPattern = "{view.level.name} - {view.purpose}", Discipline = "Architectural", BrowserFolders = new List<string> { "Architectural", "Plan", "{view.level.name}" } });
            rules.Rules.Add("Section", new ViewTypeRule { NamingPattern = "Section {view.detailNumber} - {view.purpose}", Discipline = "Architectural", BrowserFolders = new List<string> { "Architectural", "Section" } });

            return rules;
        }

        public void SaveRules(ClassificationRules rules, string filePath = null) { }
    }
}