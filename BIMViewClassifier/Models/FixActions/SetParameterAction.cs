using Autodesk.Revit.DB;

namespace BIMViewClassifier.Models.FixActions
{
    public class SetParameterAction : IFixAction
    {
        private readonly ElementId _viewId;
        private readonly string _paramName;
        private readonly string _newValue;

        public SetParameterAction(ElementId viewId, string paramName, string newValue)
        {
            _viewId = viewId;
            _paramName = paramName;
            _newValue = newValue;
        }

        public void Execute(Document doc)
        {
            var element = doc.GetElement(_viewId);
            if (element == null) return;

            var param = element.LookupParameter(_paramName);
            if (param != null && !param.IsReadOnly)
            {
                param.Set(_newValue);
            }
        }

        public string Description()
        {
            return $"Set Parameter '{_paramName}' = '{_newValue}'";
        }
    }
}