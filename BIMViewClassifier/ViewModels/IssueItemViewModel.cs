using CommunityToolkit.Mvvm.ComponentModel;
using BIMViewClassifier.Models;

namespace BIMViewClassifier.ViewModels
{
    /// <summary>
    /// ViewModel đại diện cho một dòng (row) trên DataGrid của cửa sổ Review.
    /// Kế thừa ObservableObject để tự động cập nhật UI khi thuộc tính thay đổi.
    /// </summary>
    public partial class IssueItemViewModel : ObservableObject
    {
        [ObservableProperty]
        private bool _isChecked = true; // Mặc định chọn tất cả

        [ObservableProperty]
        private string _overrideValue; // Hỗ trợ user tự sửa giá trị đề xuất

        public ClassificationIssue Issue { get; }

        public IssueItemViewModel(ClassificationIssue issue)
        {
            Issue = issue;
            _overrideValue = issue.SuggestedValue;
        }

        /// <summary>
        /// Đồng bộ giá trị user đã sửa vào lại Issue gốc trước khi Apply
        /// </summary>
        public void SyncOverrideValue()
        {
            if (!string.IsNullOrWhiteSpace(OverrideValue))
            {
                Issue.SuggestedValue = OverrideValue;
                // Nếu là lỗi sai tên, cần cập nhật cả FixAction
                if (Issue.IssueType == Models.Enums.IssueType.WrongName)
                {
                    Issue.FixAction = new Models.FixActions.RenameViewAction(Issue.ViewId, OverrideValue);
                }
            }
        }
    }
}