using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;

namespace TypeDistributor.Models;

public partial class TypeItem : ObservableObject
{
    public ElementId SymbolId { get; }
    public string Name { get; }

    [ObservableProperty]
    private bool _isSelected;

    public TypeItem(FamilySymbol symbol)
    {
        SymbolId = symbol.Id;
        Name = symbol.Name;
        IsSelected = true; // Mặc định chọn để rải tất cả các type
    }
}