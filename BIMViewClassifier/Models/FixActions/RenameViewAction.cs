using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.DB;

namespace BIMViewClassifier.Models.FixActions
{
    public class RenameViewAction : IFixAction
    {
        private readonly ElementId _viewId;
        private readonly string _newName;

        public RenameViewAction(ElementId viewId, string newName)
        {
            _viewId = viewId;
            _newName = newName;
        }

        public void Execute(Document doc)
        {
            if (doc.GetElement(_viewId) is View view)
            {
                // Lưu ý: Exception trùng tên view (Name must be unique) 
                // sẽ được try-catch ở vòng lặp thực thi (Orchestrator/ViewModel)
                view.Name = _newName;
            }
        }

        public string Description()
        {
            return $"Đổi tên view thành: {_newName}";
        }
    }
}
