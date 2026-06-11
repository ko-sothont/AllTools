using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ViewStateCopier.Models
{
    // Bắt buộc phải có "partial" khi dùng CommunityToolkit.Mvvm
    public partial class ViewItemModel : ObservableObject
    {
        public View RevitView { get; }

        [ObservableProperty]
        private bool _isSelected;

        public string ViewName => RevitView.Name;
        public string ViewTypeName => RevitView.ViewType.ToString();

        public ViewItemModel(View view)
        {
            RevitView = view;
            IsSelected = false;
        }
    }
}