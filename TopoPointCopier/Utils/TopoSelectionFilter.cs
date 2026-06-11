using Autodesk.Revit.DB;
using Autodesk.Revit.UI.Selection;

namespace TopoPointCopier.Utils;

public class TopoSelectionFilter : ISelectionFilter
{
    public bool AllowElement(Element elem)
    {
#if REVIT2024_OR_GREATER
        // Revit 2024 trở lên sử dụng Toposolid
        return elem is Toposolid;
#else
        // Revit 2023 trở xuống sử dụng TopographySurface
        return elem is Autodesk.Revit.DB.Architecture.TopographySurface;
#endif
    }

    public bool AllowReference(Reference reference, XYZ position)
    {
        return false;
    }
}