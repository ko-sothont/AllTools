using CommunityToolkit.Mvvm.ComponentModel;

namespace BIMSyncPro.Models
{
    public partial class SheetRuleModel : ObservableObject
    {
        [ObservableProperty]
        private string ruleName; // Ví dụ: Theo Level, Theo Zone [cite: 53, 54]

        [ObservableProperty]
        private string sheetPrefix; // Tiền tố (VD: A, S, M)

        [ObservableProperty]
        private int startingNumber; // Tự đánh số Sheet bắt đầu từ... [cite: 55]

        [ObservableProperty]
        private bool isSelected = true;
    }
}