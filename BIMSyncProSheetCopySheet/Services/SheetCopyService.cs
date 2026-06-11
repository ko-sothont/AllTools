using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.Revit.DB;
using BIMSyncProSheetCopy.Models;

namespace BIMSyncProSheetCopy.Services
{
    public class SheetCopyService
    {
        public void Run(Document sourceDoc, Document targetDoc, List<ElementId> sheetIds)
        {
            var builder = new SheetSnapshotBuilder();
            var snapshots = new List<SheetSnapshot>();

            foreach (var id in sheetIds) snapshots.Add(builder.Build(sourceDoc, id));

            using (TransactionGroup tg = new TransactionGroup(targetDoc, "Copy Sheets Batch (Ultimate Fix)"))
            {
                tg.Start();

                var paramSync = new SharedParamSyncService();
                paramSync.SyncSharedParametersAllCategories(sourceDoc, targetDoc, sheetIds);
                SyncAllRevisions(sourceDoc, targetDoc);

                Dictionary<string, ElementId> titleBlockMap = EnsureTitleBlockTypes(sourceDoc, targetDoc, snapshots);

                var allViewIdsToCopy = new List<ElementId>();
                foreach (var id in sheetIds)
                {
                    var sheet = sourceDoc.GetElement(id) as ViewSheet;
                    foreach (var vpId in sheet.GetAllViewports())
                    {
                        var vp = sourceDoc.GetElement(vpId) as Viewport;
                        if (!allViewIdsToCopy.Contains(vp.ViewId)) allViewIdsToCopy.Add(vp.ViewId);
                    }
                }

                Dictionary<ElementId, ElementId> viewIdMap = new Dictionary<ElementId, ElementId>();
                if (allViewIdsToCopy.Any())
                {
                    using (Transaction t = new Transaction(targetDoc, "Map or Copy Views"))
                    {
                        FailureHandlingOptions failOpt = t.GetFailureHandlingOptions();
                        failOpt.SetFailuresPreprocessor(new WarningSwallower());
                        t.SetFailureHandlingOptions(failOpt);

                        t.Start();
                        try { viewIdMap = EnsureViewsExistCrossDoc(sourceDoc, targetDoc, allViewIdsToCopy); t.Commit(); }
                        catch { t.RollBack(); }
                    }
                }

                foreach (var snapshot in snapshots)
                {
                    using (Transaction t = new Transaction(targetDoc, $"Create Sheet {snapshot.SheetNumber}"))
                    {
                        t.Start();
                        try
                        {
                            string tbKey = $"{snapshot.TitleBlockFamilyName}_{snapshot.TitleBlockTypeName}";
                            ElementId tbId = titleBlockMap.ContainsKey(tbKey) ? titleBlockMap[tbKey] : GetDefaultTitleBlock(targetDoc);

                            ViewSheet srcSheet = sourceDoc.GetElement(new ElementId(snapshot.Id)) as ViewSheet;
                            ViewSheet newSheet = null;

                            // 1. TẠO SHEET CHUI ĐÚNG VÀO ASSEMBLY
                            if (srcSheet != null && srcSheet.AssociatedAssemblyInstanceId != ElementId.InvalidElementId)
                            {
                                AssemblyInstance srcAssembly = sourceDoc.GetElement(srcSheet.AssociatedAssemblyInstanceId) as AssemblyInstance;
                                if (srcAssembly != null)
                                {
                                    // Tìm bằng Tên trước
                                    AssemblyInstance targetAssembly = new FilteredElementCollector(targetDoc)
                                        .OfClass(typeof(AssemblyInstance))
                                        .Cast<AssemblyInstance>()
                                        .FirstOrDefault(a => a.Name.Equals(srcAssembly.Name, StringComparison.OrdinalIgnoreCase));

                                    // Nếu đích bị đổi tên, tìm bằng ID
                                    if (targetAssembly == null)
                                    {
                                        Element targetAssemblyElement = targetDoc.GetElement(srcAssembly.Id);
                                        targetAssembly = targetAssemblyElement as AssemblyInstance;
                                    }

                                    // Nếu không thấy -> Copy bản mới sang
                                    if (targetAssembly == null)
                                    {
                                        targetAssembly = RecreateOrCopyAssembly(sourceDoc, targetDoc, srcAssembly);
                                    }

                                    if (targetAssembly != null)
                                    {
                                        newSheet = AssemblyViewUtils.CreateSheet(targetDoc, targetAssembly.Id, tbId);
                                    }
                                }
                            }

                            if (newSheet == null)
                            {
                                newSheet = ViewSheet.Create(targetDoc, tbId);
                            }

                            // 2. ĐẶT TÊN SHEET VÀ COPY THAM SỐ
                            newSheet.Name = snapshot.SheetName;
                            try { newSheet.SheetNumber = snapshot.SheetNumber; }
                            catch { newSheet.SheetNumber = GetSafeSheetNumber(targetDoc, snapshot.SheetNumber); }

                            if (srcSheet != null) CopySheetParameters(srcSheet, newSheet);

                            targetDoc.Regenerate();

                            // 3. COPY VIEWPORT BÌNH THƯỜNG
                            foreach (var vpSnap in snapshot.Viewports)
                            {
                                if (viewIdMap.TryGetValue(vpSnap.SourceViewId, out ElementId targetViewId))
                                {
                                    if (Viewport.CanAddViewToSheet(targetDoc, newSheet.Id, targetViewId))
                                    {
                                        Viewport vp = Viewport.Create(targetDoc, newSheet.Id, targetViewId, XYZ.Zero);
                                        ApplyViewportType(sourceDoc, srcSheet, vpSnap.SourceViewId, vp);
                                        targetDoc.Regenerate();
                                        vp.SetBoxCenter(vpSnap.Position);
                                    }
                                }
                            }

                            // 4. COPY BẢNG THỐNG KÊ (SCHEDULE) ĐÚNG THEO ASSEMBLY
                            if (srcSheet != null)
                            {
                                var sourceSchedules = new FilteredElementCollector(sourceDoc, srcSheet.Id)
                                    .OfClass(typeof(ScheduleSheetInstance))
                                    .Cast<ScheduleSheetInstance>()
                                    .ToList();

                                foreach (var srcSchedule in sourceSchedules)
                                {
                                    ViewSchedule srcViewSchedule = sourceDoc.GetElement(srcSchedule.ScheduleId) as ViewSchedule;
                                    if (srcViewSchedule != null)
                                    {
                                        ViewSchedule targetViewSchedule = null;

                                        if (srcViewSchedule.AssociatedAssemblyInstanceId != ElementId.InvalidElementId)
                                        {
                                            AssemblyInstance srcAssembly = sourceDoc.GetElement(srcViewSchedule.AssociatedAssemblyInstanceId) as AssemblyInstance;
                                            if (srcAssembly != null)
                                            {
                                                AssemblyInstance targetAssembly = new FilteredElementCollector(targetDoc)
                                                    .OfClass(typeof(AssemblyInstance))
                                                    .Cast<AssemblyInstance>()
                                                    .FirstOrDefault(a => a.Name.Equals(srcAssembly.Name, StringComparison.OrdinalIgnoreCase));

                                                if (targetAssembly != null)
                                                {
                                                    targetViewSchedule = new FilteredElementCollector(targetDoc)
                                                        .OfClass(typeof(ViewSchedule))
                                                        .Cast<ViewSchedule>()
                                                        .Where(s => s.AssociatedAssemblyInstanceId == targetAssembly.Id)
                                                        .FirstOrDefault(s => s.Name.Equals(srcViewSchedule.Name, StringComparison.OrdinalIgnoreCase));
                                                }
                                            }
                                        }
                                        else
                                        {
                                            targetViewSchedule = new FilteredElementCollector(targetDoc)
                                                .OfClass(typeof(ViewSchedule))
                                                .Cast<ViewSchedule>()
                                                .FirstOrDefault(s => s.Name.Equals(srcViewSchedule.Name, StringComparison.OrdinalIgnoreCase));
                                        }

                                        if (targetViewSchedule != null)
                                        {
                                            try { ScheduleSheetInstance.Create(targetDoc, newSheet.Id, targetViewSchedule.Id, srcSchedule.Point); } catch { }
                                        }
                                    }
                                }
                            }

                            // 5. COPY REVISION
                            var allTargetRevs = new FilteredElementCollector(targetDoc).OfCategory(BuiltInCategory.OST_Revisions).Cast<Revision>().ToList();
                            var revIdsToApply = new List<ElementId>();
                            foreach (int seq in snapshot.RevisionSequences)
                            {
                                var match = allTargetRevs.FirstOrDefault(r => r.SequenceNumber == seq);
                                if (match != null) revIdsToApply.Add(match.Id);
                            }
                            if (revIdsToApply.Any()) { try { newSheet.SetAdditionalRevisionIds(revIdsToApply); } catch { } }

                            targetDoc.Regenerate();
                            t.Commit();
                        }
                        catch { t.RollBack(); }
                    }
                }
                tg.Assimilate();
            }
        }

        private Dictionary<ElementId, ElementId> EnsureViewsExistCrossDoc(Document sourceDoc, Document targetDoc, List<ElementId> viewIds)
        {
            var map = new Dictionary<ElementId, ElementId>();
            CopyPasteOptions options = new CopyPasteOptions();
            options.SetDuplicateTypeNamesHandler(new HideAndAcceptDuplicateTypeNamesHandler());

            foreach (var vId in viewIds)
            {
                View srcView = sourceDoc.GetElement(vId) as View;
                if (srcView == null) continue;

                View existingView = null;

                if (srcView.AssociatedAssemblyInstanceId != ElementId.InvalidElementId)
                {
                    AssemblyInstance srcAssembly = sourceDoc.GetElement(srcView.AssociatedAssemblyInstanceId) as AssemblyInstance;
                    if (srcAssembly != null)
                    {
                        AssemblyInstance targetAssembly = new FilteredElementCollector(targetDoc)
                            .OfClass(typeof(AssemblyInstance))
                            .Cast<AssemblyInstance>()
                            .FirstOrDefault(a => a.Name.Equals(srcAssembly.Name, StringComparison.OrdinalIgnoreCase));

                        if (targetAssembly != null)
                        {
                            existingView = new FilteredElementCollector(targetDoc)
                                .OfClass(typeof(View))
                                .Cast<View>()
                                .Where(v => v.AssociatedAssemblyInstanceId == targetAssembly.Id)
                                .FirstOrDefault(v => v.Name.Equals(srcView.Name, StringComparison.OrdinalIgnoreCase));
                        }
                    }
                }
                else
                {
                    existingView = new FilteredElementCollector(targetDoc)
                        .OfClass(typeof(View))
                        .Cast<View>()
                        .FirstOrDefault(v => v.UniqueId == srcView.UniqueId || v.Name.Equals(srcView.Name, StringComparison.OrdinalIgnoreCase));
                }

                if (existingView != null)
                {
                    if (Viewport.CanAddViewToSheet(targetDoc, ElementId.InvalidElementId, existingView.Id))
                    {
                        map[vId] = existingView.Id;
                    }
                    else
                    {
                        if (existingView.CanViewBeDuplicated(ViewDuplicateOption.WithDetailing))
                            map[vId] = existingView.Duplicate(ViewDuplicateOption.WithDetailing);
                        else if (existingView.CanViewBeDuplicated(ViewDuplicateOption.Duplicate))
                            map[vId] = existingView.Duplicate(ViewDuplicateOption.Duplicate);
                    }

                    ForceUpdateAndApplyTemplate(sourceDoc, srcView, targetDoc, targetDoc.GetElement(map[vId]) as View, options);
                    continue;
                }

                try
                {
                    var copiedViews = ElementTransformUtils.CopyElements(sourceDoc, new List<ElementId> { srcView.Id }, targetDoc, Transform.Identity, options);

                    if (copiedViews != null && copiedViews.Count > 0)
                    {
                        ElementId newViewId = copiedViews.First();
                        map[vId] = newViewId;
                        View newView = targetDoc.GetElement(newViewId) as View;

                        if (newView != null)
                        {
                            try { newView.Name = srcView.Name; } catch { }
                            Parameter newAnnoCrop = newView.get_Parameter(BuiltInParameter.VIEWER_ANNOTATION_CROP_ACTIVE);
                            if (newAnnoCrop != null && !newAnnoCrop.IsReadOnly) newAnnoCrop.Set(1);

                            ForceUpdateAndApplyTemplate(sourceDoc, srcView, targetDoc, newView, options);
                            targetDoc.Regenerate();

                            var viewElements = new FilteredElementCollector(sourceDoc, srcView.Id)
                                .WhereElementIsNotElementType()
                                .ToElementIds()
                                .Where(id => {
                                    var el = sourceDoc.GetElement(id);
                                    if (el == null) return false;
                                    return el is IndependentTag || el is Dimension || el is TextNote || el is CurveElement || el is FilledRegion || el is RevisionCloud || (el.Category != null && el.Category.BuiltInCategory == BuiltInCategory.OST_DetailComponents);
                                }).ToList();

                            if (viewElements.Any())
                            {
                                try { ElementTransformUtils.CopyElements(srcView, viewElements, newView, Transform.Identity, options); }
                                catch
                                {
                                    foreach (var elId in viewElements)
                                    {
                                        try { ElementTransformUtils.CopyElements(srcView, new List<ElementId> { elId }, newView, Transform.Identity, options); } catch { }
                                    }
                                }
                            }
                        }
                    }
                }
                catch { }
            }
            return map;
        }

        private AssemblyInstance RecreateOrCopyAssembly(Document srcDoc, Document targetDoc, AssemblyInstance srcAssembly)
        {
            try
            {
                var memberIds = srcAssembly.GetMemberIds();
                var validTargetIds = new List<ElementId>();
                foreach (var id in memberIds)
                {
                    if (targetDoc.GetElement(id) != null) validTargetIds.Add(id);
                }

                if (validTargetIds.Any())
                {
                    AssemblyInstance newAssembly = AssemblyInstance.Create(targetDoc, validTargetIds, srcAssembly.Category.Id);
                    targetDoc.Regenerate();
                    try { newAssembly.AssemblyTypeName = srcAssembly.Name; } catch { }
                    return newAssembly;
                }

                CopyPasteOptions options = new CopyPasteOptions();
                options.SetDuplicateTypeNamesHandler(new HideAndAcceptDuplicateTypeNamesHandler());

                var copiedIds = ElementTransformUtils.CopyElements(srcDoc, new List<ElementId> { srcAssembly.Id }, targetDoc, Transform.Identity, options);

                AssemblyInstance copiedAssembly = null;
                foreach (var id in copiedIds)
                {
                    var elem = targetDoc.GetElement(id);
                    if (elem is AssemblyInstance)
                    {
                        copiedAssembly = elem as AssemblyInstance;
                        break;
                    }
                }

                if (copiedAssembly != null)
                {
                    try { copiedAssembly.AssemblyTypeName = srcAssembly.Name; } catch { }
                    return copiedAssembly;
                }
            }
            catch { }
            return null;
        }

        private void ForceUpdateAndApplyTemplate(Document sourceDoc, View srcView, Document targetDoc, View targetView, CopyPasteOptions options)
        {
            if (srcView.ViewTemplateId == ElementId.InvalidElementId)
            {
                targetView.ViewTemplateId = ElementId.InvalidElementId;
                return;
            }

            View srcTemplate = sourceDoc.GetElement(srcView.ViewTemplateId) as View;
            if (srcTemplate == null) return;

            View existingTemplate = new FilteredElementCollector(targetDoc)
                .OfClass(typeof(View))
                .Cast<View>()
                .FirstOrDefault(v => v.IsTemplate && v.Name.Equals(srcTemplate.Name, StringComparison.OrdinalIgnoreCase));

            ElementId finalTemplateId = ElementId.InvalidElementId;

            if (existingTemplate != null)
            {
                try
                {
                    string oldName = existingTemplate.Name;
                    existingTemplate.Name = oldName + "_OLD_" + Guid.NewGuid().ToString().Substring(0, 5);

                    var copiedIds = ElementTransformUtils.CopyElements(sourceDoc, new List<ElementId> { srcTemplate.Id }, targetDoc, Transform.Identity, options);

                    if (copiedIds != null && copiedIds.Any())
                    {
                        finalTemplateId = copiedIds.First();
                        var viewsUsingOldTemplate = new FilteredElementCollector(targetDoc)
                            .OfClass(typeof(View))
                            .Cast<View>()
                            .Where(v => v.ViewTemplateId == existingTemplate.Id);
                        foreach (var v in viewsUsingOldTemplate)
                        {
                            try { v.ViewTemplateId = finalTemplateId; } catch { }
                        }
                        targetDoc.Delete(existingTemplate.Id);
                    }
                    else
                    {
                        existingTemplate.Name = oldName;
                        finalTemplateId = existingTemplate.Id;
                    }
                }
                catch { finalTemplateId = existingTemplate.Id; }
            }
            else
            {
                try
                {
                    var copiedIds = ElementTransformUtils.CopyElements(sourceDoc, new List<ElementId> { srcTemplate.Id }, targetDoc, Transform.Identity, options);
                    if (copiedIds != null && copiedIds.Any()) finalTemplateId = copiedIds.First();
                }
                catch { }
            }

            if (finalTemplateId != ElementId.InvalidElementId)
            {
                try { targetView.ViewTemplateId = finalTemplateId; } catch { }
            }
        }

        private void CopySheetParameters(ViewSheet srcSheet, ViewSheet targetSheet)
        {
            foreach (Parameter srcParam in srcSheet.Parameters)
            {
                if (srcParam.IsReadOnly) continue;
                if (srcParam.Id.IntegerValue == (int)BuiltInParameter.SHEET_NUMBER ||
                    srcParam.Id.IntegerValue == (int)BuiltInParameter.SHEET_NAME) continue;

                Parameter targetParam = targetSheet.LookupParameter(srcParam.Definition.Name);
                if (targetParam != null && !targetParam.IsReadOnly)
                {
                    try
                    {
                        switch (srcParam.StorageType)
                        {
                            case StorageType.Integer: targetParam.Set(srcParam.AsInteger()); break;
                            case StorageType.Double: targetParam.Set(srcParam.AsDouble()); break;
                            case StorageType.String: targetParam.Set(srcParam.AsString()); break;
                            case StorageType.ElementId: targetParam.Set(srcParam.AsElementId()); break;
                        }
                    }
                    catch { }
                }
            }
        }

        private Dictionary<string, ElementId> EnsureTitleBlockTypes(Document sourceDoc, Document targetDoc, List<SheetSnapshot> snapshots)
        {
            var map = new Dictionary<string, ElementId>();
            var neededTypes = snapshots.Select(s => new { Fam = s.TitleBlockFamilyName, Typ = s.TitleBlockTypeName }).Distinct();

            foreach (var item in neededTypes)
            {
                if (string.IsNullOrEmpty(item.Fam) || string.IsNullOrEmpty(item.Typ)) continue;
                string key = $"{item.Fam}_{item.Typ}";

                ElementId existingId = FindTitleBlockType(targetDoc, item.Fam, item.Typ);
                if (existingId != ElementId.InvalidElementId)
                {
                    map[key] = existingId;
                    continue;
                }

                Family sourceFamily = new FilteredElementCollector(sourceDoc)
                    .OfClass(typeof(Family))
                    .Cast<Family>()
                    .FirstOrDefault(f => f.Name.Equals(item.Fam, StringComparison.OrdinalIgnoreCase));

                if (sourceFamily != null && sourceFamily.IsEditable)
                {
                    try
                    {
                        Document famDoc = sourceDoc.EditFamily(sourceFamily);
                        string tempPath = Path.Combine(Path.GetTempPath(), item.Fam + ".rfa");
                        if (File.Exists(tempPath)) File.Delete(tempPath);

                        famDoc.SaveAs(tempPath);
                        famDoc.Close(false);

                        using (Transaction t = new Transaction(targetDoc, "Load TitleBlock Family"))
                        {
                            t.Start();
                            Family loadedFamily = null;
                            if (targetDoc.LoadFamily(tempPath, out loadedFamily))
                            {
                                ElementId newTypeId = FindTitleBlockType(targetDoc, item.Fam, item.Typ);
                                if (newTypeId != ElementId.InvalidElementId) map[key] = newTypeId;
                            }
                            t.Commit();
                        }
                        try { File.Delete(tempPath); } catch { }
                    }
                    catch { }
                }
            }
            return map;
        }

        private ElementId FindTitleBlockType(Document doc, string familyName, string typeName)
        {
            var type = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_TitleBlocks)
                .WhereElementIsElementType()
                .Cast<FamilySymbol>()
                .FirstOrDefault(t => t.FamilyName.Equals(familyName, StringComparison.OrdinalIgnoreCase) &&
                                     t.Name.Equals(typeName, StringComparison.OrdinalIgnoreCase));
            return type?.Id ?? ElementId.InvalidElementId;
        }

        private ElementId GetDefaultTitleBlock(Document doc)
        {
            return new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_TitleBlocks).WhereElementIsElementType().FirstOrDefault()?.Id ?? ElementId.InvalidElementId;
        }

        private void ApplyViewportType(Document sourceDoc, ViewSheet srcSheet, ElementId sourceViewId, Viewport targetVp)
        {
            try
            {
                if (srcSheet == null) return;

                Viewport sourceVp = null;
                foreach (ElementId vpId in srcSheet.GetAllViewports())
                {
                    Viewport tempVp = sourceDoc.GetElement(vpId) as Viewport;
                    if (tempVp != null && tempVp.ViewId == sourceViewId)
                    {
                        sourceVp = tempVp;
                        break;
                    }
                }

                if (sourceVp == null) return;

                ElementType sourceVpType = sourceDoc.GetElement(sourceVp.GetTypeId()) as ElementType;
                if (sourceVpType == null) return;

                Document targetDoc = targetVp.Document;
                ElementType targetVpType = new FilteredElementCollector(targetDoc)
                    .OfClass(typeof(ElementType))
                    .Cast<ElementType>()
                    .FirstOrDefault(t => t.Name.Equals(sourceVpType.Name, StringComparison.OrdinalIgnoreCase) && t.FamilyName == sourceVpType.FamilyName);

                if (targetVpType != null && targetVp.GetTypeId() != targetVpType.Id)
                {
                    targetVp.ChangeTypeId(targetVpType.Id);
                }
            }
            catch { }
        }

        private string GetSafeSheetNumber(Document doc, string baseNumber)
        {
            if (string.IsNullOrEmpty(baseNumber)) return "Unnamed";
            var existingNumbers = new FilteredElementCollector(doc).OfClass(typeof(ViewSheet)).Cast<ViewSheet>().Select(s => s.SheetNumber).ToList();
            string safeNumber = baseNumber;
            int suffix = 1;
            while (existingNumbers.Any(n => n.Equals(safeNumber, StringComparison.OrdinalIgnoreCase)))
            {
                safeNumber = baseNumber + "_" + suffix.ToString();
                suffix++;
            }
            return safeNumber;
        }

        private void SyncAllRevisions(Document sourceDoc, Document targetDoc)
        {
            var sourceRevisions = new FilteredElementCollector(sourceDoc).OfCategory(BuiltInCategory.OST_Revisions).Cast<Revision>().OrderBy(r => r.SequenceNumber).ToList();
            var targetRevisions = new FilteredElementCollector(targetDoc).OfCategory(BuiltInCategory.OST_Revisions).Cast<Revision>().OrderBy(r => r.SequenceNumber).ToList();
            using (Transaction t = new Transaction(targetDoc, "Sync Revisions"))
            {
                t.Start();
                for (int i = 0; i < sourceRevisions.Count; i++)
                {
                    Revision srcRev = sourceRevisions[i];
                    Revision targetRev = null;
                    if (i < targetRevisions.Count) targetRev = targetRevisions[i];
                    else try { targetRev = Revision.Create(targetDoc); } catch { }

                    if (targetRev != null)
                    {
                        try
                        {
                            bool wasIssued = targetRev.Issued;
                            if (wasIssued) targetRev.Issued = false;
                            targetRev.Description = srcRev.Description;
                            targetRev.RevisionDate = srcRev.RevisionDate;
                            targetRev.IssuedBy = srcRev.IssuedBy;
                            targetRev.IssuedTo = srcRev.IssuedTo;
                            targetRev.Issued = srcRev.Issued;
                        }
                        catch { }
                    }
                }
                t.Commit();
            }
        }

        public class WarningSwallower : IFailuresPreprocessor
        {
            public FailureProcessingResult PreprocessFailures(FailuresAccessor a)
            {
                IList<FailureMessageAccessor> failures = a.GetFailureMessages();
                if (failures.Count == 0) return FailureProcessingResult.Continue;
                bool hasResolvedErrors = false;
                foreach (FailureMessageAccessor f in failures)
                {
                    FailureSeverity severity = f.GetSeverity();
                    if (severity == FailureSeverity.Warning) a.DeleteWarning(f);
                    else if (severity == FailureSeverity.Error)
                    {
                        if (f.HasResolutions()) { a.ResolveFailure(f); hasResolvedErrors = true; }
                        else
                        {
                            var failingIds = f.GetFailingElementIds();
                            if (failingIds.Any()) { a.DeleteElements(failingIds.ToList()); hasResolvedErrors = true; }
                        }
                    }
                }
                return hasResolvedErrors ? FailureProcessingResult.ProceedWithCommit : FailureProcessingResult.Continue;
            }
        }

        public class HideAndAcceptDuplicateTypeNamesHandler : IDuplicateTypeNamesHandler
        {
            public DuplicateTypeAction OnDuplicateTypeNamesFound(DuplicateTypeNamesHandlerArgs args)
            {
                return DuplicateTypeAction.UseDestinationTypes;
            }
        }
    }
}