using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BIMSyncPro.Models
{
    public partial class ViewTemplateModel : ObservableObject
    {
        [ObservableProperty]
        private string templateName;

        [ObservableProperty]
        private bool hasDifference; // True nếu có Scale khác, Filter khác, VG khác [cite: 36, 37, 38]

        [ObservableProperty]
        private string differenceDetails; // Chuỗi mô tả lỗi (VD: "Sai Scale", "Thiếu Filter")

        [ObservableProperty]
        private string selectedAction = "Overwrite";

        [ObservableProperty]
        private bool isSelected = true;

        // Lưu ID thực tế của Template để ViewModel gọi API
        public ElementId TemplateId { get; set; }
    }
}