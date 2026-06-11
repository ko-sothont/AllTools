using BIMViewClassifier.Models;

namespace BIMViewClassifier.Services.Interfaces
{
    /// <summary>
    /// Service xử lý việc phân giải chuỗi template (Pattern) và so khớp chuỗi.
    /// </summary>
    public interface INamingPatternEngine
    {
        /// <summary>
        /// Thay thế các token (vd: {view.level.name}) trong template bằng giá trị thực tế lấy từ ViewContext.
        /// </summary>
        /// <param name="template">Chuỗi mẫu từ JSON rule.</param>
        /// <param name="context">Context chứa thông tin của View hiện tại.</param>
        /// <returns>Chuỗi tên/thư mục hoàn chỉnh đã được resolve.</returns>
        string Resolve(string template, ViewContext context);

        /// <summary>
        /// Kiểm tra xem tên view thực tế có khớp với tên mong đợi không (Soft match: bỏ qua viết hoa/thường, khoảng trắng thừa).
        /// </summary>
        /// <param name="actualName">Tên hiện tại của View.</param>
        /// <param name="expectedName">Tên mong đợi (đã được resolve).</param>
        /// <returns>True nếu khớp, False nếu cần phải rename.</returns>
        bool MatchesPattern(string actualName, string expectedName);
    }
}