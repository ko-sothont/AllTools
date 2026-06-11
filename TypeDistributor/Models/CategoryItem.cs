using System.Collections.ObjectModel;

namespace TypeDistributor.Models;

public class CategoryItem
{
    public string Name { get; }
    public ObservableCollection<FamilyItem> Families { get; } = new();

    public CategoryItem(string name)
    {
        Name = name;
    }
}