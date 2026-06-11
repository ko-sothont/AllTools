using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using BIMSyncProSheetCopy.Models;

namespace BIMSyncProSheetCopy.Services
{
    public class SheetSnapshotBuilder
    {
        public SheetSnapshot Build(Document doc, ElementId sheetId)
        {
            var sheet = doc.GetElement(sheetId) as ViewSheet;
            var snapshot = new SheetSnapshot
            {
                Id = sheetId.IntegerValue,
                SheetNumber = sheet.SheetNumber,
                SheetName = sheet.Name
            };

            var sheetType = doc.GetElement(sheet.GetTypeId()) as ElementType;
            if (sheetType != null) snapshot.SheetTypeName = sheetType.Name;

            var titleBlock = new FilteredElementCollector(doc, sheetId)
                .OfCategory(BuiltInCategory.OST_TitleBlocks)
                .OfClass(typeof(FamilyInstance))
                .Cast<FamilyInstance>().FirstOrDefault();

            if (titleBlock != null)
            {
                snapshot.TitleBlockFamilyName = titleBlock.Symbol.FamilyName;
                snapshot.TitleBlockTypeName = titleBlock.Symbol.Name;
            }

            foreach (Parameter param in sheet.Parameters)
            {
                if (!param.IsReadOnly)
                {
                    string paramName = param.Definition.Name;
                    string paramValue = string.Empty;
                    switch (param.StorageType)
                    {
                        case StorageType.String: paramValue = param.AsString() ?? ""; break;
                        case StorageType.Integer: paramValue = param.AsInteger().ToString(); break;
                        case StorageType.Double: paramValue = param.AsDouble().ToString(); break;
                    }
                    if (!snapshot.Parameters.ContainsKey(paramName)) snapshot.Parameters[paramName] = paramValue;
                }
            }

            foreach (ElementId vpId in sheet.GetAllViewports())
            {
                var viewport = doc.GetElement(vpId) as Viewport;
                var view = doc.GetElement(viewport.ViewId) as View;
                snapshot.Viewports.Add(new ViewportSnapshot
                {
                    SourceViewId = view.Id,
                    ViewName = view.Name,
                    Position = viewport.GetBoxCenter(),
                    ViewType = view.ViewType
                });
            }

            foreach (ElementId revId in sheet.GetAllRevisionIds())
            {
                var rev = doc.GetElement(revId) as Revision;
                if (rev != null) snapshot.RevisionSequences.Add(rev.SequenceNumber);
            }

            return snapshot;
        }
    }
}