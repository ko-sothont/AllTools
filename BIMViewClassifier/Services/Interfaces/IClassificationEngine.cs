using System.Collections.Generic;
using Autodesk.Revit.DB;
using BIMViewClassifier.Models;

namespace BIMViewClassifier.Services.Interfaces
{
    /// <summary>
    /// Service chính chịu trách nhiệm quét và phân tích các View để tìm ra lỗi (sai tên, sai thư mục, sai discipline).
    /// </summary>
    public interface IClassificationEngine
    {
        /// <summary>
        /// Duyệt qua danh sách view được cấp và đối chiếu với bộ Rules.
        /// </summary>
        /// <param name="doc">Revit Document hiện hành.</param>
        /// <param name="views">Danh sách view cần quét (All hoặc Selected).</param>
        /// <param name="rules">Bộ quy tắc phân loại đã được load từ JSON.</param>
        /// <returns>Danh sách các Issue phát hiện được, kèm theo Action để sửa.</returns>
        List<ClassificationIssue> AnalyzeViews(Document doc, IEnumerable<View> views, ClassificationRules rules);
    }
}