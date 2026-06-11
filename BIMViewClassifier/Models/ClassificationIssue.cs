using Autodesk.Revit.DB;
using BIMViewClassifier.Models.Enums;
using BIMViewClassifier.Models.FixActions;

namespace BIMViewClassifier.Models
{
    /// <summary>
    /// Chứa thông tin về một vấn đề (issue) liên quan đến việc phân loại View.
    /// </summary>
    public class ClassificationIssue
    {
        /// <summary>ID của View bị lỗi.</summary>
        public ElementId ViewId { get; set; }

        /// <summary>Tên hiện tại của View.</summary>
        public string ViewName { get; set; }

        /// <summary>Loại lỗi phát hiện (Sai tên, sai discipline, sai thư mục...).</summary>
        public IssueType IssueType { get; set; }

        /// <summary>Giá trị hiện tại đang bị sai.</summary>
        public string CurrentValue { get; set; }

        /// <summary>Giá trị đề xuất từ hệ thống dựa trên JSON Rules.</summary>
        public string SuggestedValue { get; set; }

        /// <summary>Hành động sửa lỗi (Command Pattern) sẽ được thực thi nếu user Apply.</summary>
        public IFixAction FixAction { get; set; }

        /// <summary>Mức độ nghiêm trọng của lỗi để cảnh báo trên UI.</summary>
        public Severity Severity { get; set; }
    }
}