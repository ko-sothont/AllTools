using CommunityToolkit.Mvvm.ComponentModel;

namespace BIMSyncPro.Models
{
    public partial class SharedParamModel : ObservableObject
    {
        [ObservableProperty]
        private string parameterName;

        [ObservableProperty]
        private string groupName; // Group parameter đúng vị trí (Data, Graphics...) [cite: 32]

        [ObservableProperty]
        private string targetCategory; // Bind Category (VD: Views, Sheets) 

        [ObservableProperty]
        private bool isSelected = true; // Để tạo Checkbox trên UI
    }
}