using System.Collections.Generic;
using Autodesk.Revit.DB;

namespace BIMViewClassifier.Models.FixActions
{
    public class SetFolderAction : IFixAction
    {
        private readonly ElementId _viewId;
        private readonly List<string> _newFolderPath;

        public SetFolderAction(ElementId viewId, List<string> newFolderPath)
        {
            _viewId = viewId;
            _newFolderPath = newFolderPath;
        }

        public void Execute(Document doc)
        {
            // Tạm thời bỏ qua thao tác set parameter động vì Revit API không hỗ trợ GetFolderFields
            // Sẽ cần hardcode các parameter cụ thể (VD: "Discipline", "Sub-Discipline") tùy theo dự án thực tế sau
        }

        public string Description() => $"Chuyển thư mục về: {string.Join(" > ", _newFolderPath)}";
    }
}