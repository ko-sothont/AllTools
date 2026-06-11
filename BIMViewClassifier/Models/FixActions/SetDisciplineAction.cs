using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.DB;
using BIMViewClassifier.Services; // Cần using để gọi DisciplineMapper

namespace BIMViewClassifier.Models.FixActions
{
    public class SetDisciplineAction : IFixAction
    {
        private readonly ElementId _viewId;
        private readonly string _expectedDiscipline;

        public SetDisciplineAction(ElementId viewId, string expectedDiscipline)
        {
            _viewId = viewId;
            _expectedDiscipline = expectedDiscipline;
        }

        public void Execute(Document doc)
        {
            if (doc.GetElement(_viewId) is View view)
            {
                // Gọi DisciplineMapper để chuyển string từ JSON thành Enum của Revit
                var disciplineEnum = DisciplineMapper.FromString(_expectedDiscipline);
                view.Discipline = disciplineEnum;
            }
        }

        public string Description()
        {
            return $"Set Discipline thành: {_expectedDiscipline}";
        }
    }
}
