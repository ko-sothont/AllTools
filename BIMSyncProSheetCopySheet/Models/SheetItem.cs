using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;
namespace BIMSyncProSheetCopy.Models
{
    public partial class SheetItem : ObservableObject
    {
        public string Name { get; set; }
        public ElementId Id { get; set; }
        public override string ToString() => Name;

        public string SheetNumber { get; set; }
        public string SheetName { get; set; }
        public string AssemblyName { get; set; }

        [ObservableProperty]
        private bool _isSelected = false;
        // Tự động format tên hiển thị lên UI
        public string DisplayName => string.IsNullOrEmpty(AssemblyName)
            ? $"[{SheetNumber}] {SheetName}"
            : $"[{SheetNumber}] {SheetName} - {AssemblyName}";
    }
}