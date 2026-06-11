using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;

namespace TopoPointCopier.Models;

public partial class TopoItem : ObservableObject
{
    public Element Element { get; }

    // Tên hiển thị trên dropdown
    public string DisplayName { get; }

    // Biến lưu trạng thái check chọn làm Topo nguồn
    [ObservableProperty]
    private bool _isSelected;

    public TopoItem(Element element)
    {
        Element = element;
        DisplayName = $"{element.Name} (ID: {element.Id})";
    }
}