using System.Collections.ObjectModel;
using Autodesk.Revit.DB;

namespace TypeDistributor.Models;

public class FamilyItem
{
    public ElementId FamilyId { get; }
    public string Name { get; }
    public ObservableCollection<TypeItem> Types { get; } = new();
    public FamilyPlacementType PlacementType { get; }

    public FamilyItem(Family family)
    {
        FamilyId = family.Id;
        Name = family.Name;
        PlacementType = family.FamilyPlacementType;
    }
}