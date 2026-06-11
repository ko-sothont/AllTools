using CommunityToolkit.Mvvm.ComponentModel;

namespace TopoPointCopier.Models;

public partial class TopoSettings : ObservableObject
{
    // Dung sai biên dạng (feet). Mặc định khoảng 3mm.
    [ObservableProperty]
    private double _boundaryTolerance = 0.01;

    // Có ghi đè / gộp các điểm bị trùng tọa độ XY không?
    [ObservableProperty]
    private bool _replaceExistingPoints = false;

    // Có sao chép các điểm nằm đúng trên đường Boundary hay không?
    [ObservableProperty]
    private bool _includeBoundaryPoints = true;
}