using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using BIMViewClassifier.Models;
using BIMViewClassifier.Models.Enums;
using BIMViewClassifier.Models.FixActions;
using BIMViewClassifier.Services.Interfaces;

namespace BIMViewClassifier.Services
{
    public class ClassificationEngine : IClassificationEngine
    {
        private readonly INamingPatternEngine _patternEngine;
        private readonly BrowserFolderController _folderController;

        public ClassificationEngine(INamingPatternEngine patternEngine)
        {
            _patternEngine = patternEngine;
            _folderController = new BrowserFolderController();
        }

        public List<ClassificationIssue> AnalyzeViews(Document doc, IEnumerable<View> views, ClassificationRules rules)
        {
            var issues = new List<ClassificationIssue>();

            foreach (var view in views)
            {
                if (view.IsTemplate || !view.CanBePrinted) continue;

                string viewTypeStr = view.ViewType.ToString();
                if (!rules.Rules.TryGetValue(viewTypeStr, out var ruleForType)) continue;

                // 1. Check Discipline
                if (!string.IsNullOrEmpty(ruleForType.Discipline))
                {
                    string currentDiscipline = DisciplineMapper.ToString(view.Discipline);
                    if (currentDiscipline != ruleForType.Discipline)
                    {
                        issues.Add(new ClassificationIssue
                        {
                            ViewId = view.Id,
                            ViewName = view.Name,
                            IssueType = IssueType.WrongDiscipline,
                            CurrentValue = currentDiscipline,
                            SuggestedValue = ruleForType.Discipline,
                            Severity = Severity.Warning,
                            FixAction = new SetDisciplineAction(view.Id, ruleForType.Discipline)
                        });
                    }
                }
            }
            return issues;
        }
    }
}