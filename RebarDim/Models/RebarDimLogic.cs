using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RebarDim.Models
{
    public class RebarDimLogic
    {
        private class RebarData
        {
            public Reference Ref { get; set; }
            public XYZ Position { get; set; }
        }

        public void ExecuteAutoDim(UIDocument uidoc)
        {
            Document doc = uidoc.Document;
            View activeView = doc.ActiveView;

            try
            {
                IList<Reference> selectedRefs = uidoc.Selection.PickObjects(ObjectType.Element, new RebarSelectionFilter(), "Quét chọn TOÀN BỘ thép cột -> Finish");
                if (selectedRefs.Count == 0) return;

                using (Transaction t = new Transaction(doc, "Auto Dim - Overall Text On Line"))
                {
                    t.Start();

                    List<RebarData> rawData = new List<RebarData>();
                    List<Rebar> stirrups = new List<Rebar>();
                    ElementId hostId = ElementId.InvalidElementId;

                    foreach (Reference r in selectedRefs)
                    {
                        Rebar rebar = doc.GetElement(r) as Rebar;
                        if (rebar == null) continue;

                        if (IsMainVerticalRebar(rebar, activeView))
                        {
                            ExtractMainRebarCenterOnly(rebar, activeView, rawData);
                        }
                        else
                        {
                            stirrups.Add(rebar);
                        }

                        if (hostId == ElementId.InvalidElementId) hostId = rebar.GetHostId();
                    }

                    if (rawData.Count < 2)
                    {
                        TaskDialog.Show("Lỗi", "Không tìm thấy tâm thép dọc. Đảm bảo Detail Level là Fine.");
                        t.RollBack();
                        return;
                    }

                    double groupTol = 50.0 / 304.8;
                    List<RebarData> leftGroup = GetPerimeterRebars(rawData, true, true, groupTol);
                    List<RebarData> rightGroup = GetPerimeterRebars(rawData, true, false, groupTol);
                    List<RebarData> bottomGroup = GetPerimeterRebars(rawData, false, true, groupTol);
                    List<RebarData> topGroup = GetPerimeterRebars(rawData, false, false, groupTol);

                    // Dim chi tiết 
                    ProcessDetailedSide(doc, activeView, hostId, leftGroup, activeView.UpDirection, -activeView.RightDirection);
                    ProcessDetailedSide(doc, activeView, hostId, topGroup, activeView.RightDirection, activeView.UpDirection);

                    // Dim tổng
                    ProcessOverallSide(doc, activeView, hostId, rightGroup, activeView.UpDirection, activeView.RightDirection, stirrups);
                    ProcessOverallSide(doc, activeView, hostId, bottomGroup, activeView.RightDirection, -activeView.UpDirection, stirrups);

                    t.Commit();
                }
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException) { }
            catch (Exception ex) { TaskDialog.Show("Lỗi", ex.Message); }
        }

        private bool IsMainVerticalRebar(Rebar rebar, View view)
        {
            var curves = rebar.GetCenterlineCurves(false, false, false, MultiplanarOption.IncludeOnlyPlanarCurves, 0);
            return curves.Any(c => c is Line l && Math.Abs(l.Direction.DotProduct(view.ViewDirection)) > 0.8);
        }

        private void ExtractMainRebarCenterOnly(Rebar rebar, View view, List<RebarData> data)
        {
            Options opt = new Options { ComputeReferences = true, View = view, IncludeNonVisibleObjects = true };
            GeometryElement geom = rebar.get_Geometry(opt);
            if (geom == null) return;

            CylindricalFace bestFace = null;
            double maxArea = -1;
            Line bestLine = null;
            double maxLength = -1;

            Action<GeometryElement> extract = null;
            extract = (g) => {
                foreach (GeometryObject obj in g)
                {
                    if (obj is Solid s)
                    {
                        foreach (Face f in s.Faces)
                        {
                            if (f is CylindricalFace cyl && Math.Abs(cyl.Axis.DotProduct(view.ViewDirection)) > 0.9 && f.Reference != null)
                            {
                                if (cyl.Area > maxArea)
                                {
                                    maxArea = cyl.Area;
                                    bestFace = cyl;
                                }
                            }
                        }
                    }
                    else if (obj is Line line && Math.Abs(line.Direction.DotProduct(view.ViewDirection)) > 0.9 && line.Reference != null)
                    {
                        if (line.Length > maxLength)
                        {
                            maxLength = line.Length;
                            bestLine = line;
                        }
                    }
                    else if (obj is GeometryInstance inst) extract(inst.GetInstanceGeometry());
                }
            };
            extract(geom);

            if (bestFace != null) data.Add(new RebarData { Ref = bestFace.Reference, Position = bestFace.Origin });
            else if (bestLine != null) data.Add(new RebarData { Ref = bestLine.Reference, Position = bestLine.Origin });
        }

        private void ProcessDetailedSide(Document doc, View view, ElementId hostId, List<RebarData> faceRebars, XYZ dimDir, XYZ pushDir)
        {
            if (faceRebars.Count < 2) return;

            double tol = 5.0 / 304.8;
            List<RebarData> cleanData = new List<RebarData>();
            foreach (var item in faceRebars)
            {
                if (!cleanData.Any(c => Math.Abs(c.Position.DotProduct(dimDir) - item.Position.DotProduct(dimDir)) < tol))
                    cleanData.Add(item);
            }

            cleanData = cleanData.OrderBy(x => x.Position.DotProduct(dimDir)).ToList();
            if (cleanData.Count < 2) return;

            ReferenceArray refArray = new ReferenceArray();

            if (hostId != ElementId.InvalidElementId)
            {
                PlanarFace minFace, maxFace;
                GetSmartConcreteEdges(doc, hostId, view, dimDir, cleanData, out minFace, out maxFace);

                if (minFace?.Reference != null) refArray.Append(minFace.Reference);
                foreach (var d in cleanData) refArray.Append(d.Ref);
                if (maxFace?.Reference != null) refArray.Append(maxFace.Reference);
            }
            else
            {
                foreach (var d in cleanData) refArray.Append(d.Ref);
            }

            double a = (3.5 / 304.8) * view.Scale;
            double baseOffset = 300.0 / 304.8;
            double offset = baseOffset + (3.0 * a);

            XYZ extremePt = cleanData.First(d => Math.Abs(d.Position.DotProduct(pushDir) - cleanData.Max(p => p.Position.DotProduct(pushDir))) < 0.001).Position;
            Line dimLine = Line.CreateUnbound(extremePt + pushDir * offset, dimDir);

            Dimension dim = doc.Create.NewDimension(view, dimLine, refArray);
            StaggerPerfectly(doc, dim, view, pushDir, dimDir);
        }

        // =========================================================
        // ĐÃ SỬA: ĐỂ REVIT TỰ ĐẶT CHỮ NẰM TRÊN ĐƯỜNG DIM TỔNG (2a)
        // =========================================================
        private void ProcessOverallSide(Document doc, View view, ElementId hostId, List<RebarData> faceGroup, XYZ dimDir, XYZ pushDir, List<Rebar> stirrups)
        {
            if (faceGroup.Count < 2) return;

            var sorted = faceGroup.OrderBy(x => x.Position.DotProduct(dimDir)).ToList();
            ReferenceArray refArray = new ReferenceArray();

            PlanarFace minFace, maxFace;
            GetSmartConcreteEdges(doc, hostId, view, dimDir, sorted, out minFace, out maxFace);

            if (minFace?.Reference != null) refArray.Append(minFace.Reference);

            Reference minStirrupRef = GetExtremeStirrupReference(stirrups, view, dimDir, false);
            Reference maxStirrupRef = GetExtremeStirrupReference(stirrups, view, dimDir, true);

            if (minStirrupRef != null) refArray.Append(minStirrupRef);
            else refArray.Append(sorted.First().Ref);

            if (maxStirrupRef != null) refArray.Append(maxStirrupRef);
            else refArray.Append(sorted.Last().Ref);

            if (maxFace?.Reference != null) refArray.Append(maxFace.Reference);

            double a = (3.5 / 304.8) * view.Scale;
            double baseOffset = 300.0 / 304.8;

            // Đường chấm đỏ neo ở mốc 2a
            double offset = baseOffset + (2.0 * a);

            XYZ extremePt = sorted.First(d => Math.Abs(d.Position.DotProduct(pushDir) - sorted.Max(p => p.Position.DotProduct(pushDir))) < 0.001).Position;
            Line dimLine = Line.CreateUnbound(extremePt + pushDir * offset, dimDir);

            Dimension dim = doc.Create.NewDimension(view, dimLine, refArray);

            // Không can thiệp vào TextPosition nữa để chữ tự động nằm đè lên đường Dim gốc.

            // Vẫn đảm bảo tắt Leader (đường dóng) cho Dim tổng cho sạch sẽ
            Parameter leaderParam = dim.get_Parameter(BuiltInParameter.DIM_LEADER);
            if (leaderParam == null) leaderParam = dim.LookupParameter("Leader");
            if (leaderParam != null && !leaderParam.IsReadOnly)
            {
                leaderParam.Set(0);
            }
        }

        private Reference GetExtremeStirrupReference(List<Rebar> stirrups, View view, XYZ dimDir, bool isMax)
        {
            Reference extremeRef = null;
            double extremeVal = isMax ? double.MinValue : double.MaxValue;
            Options opt = new Options { ComputeReferences = true, View = view, IncludeNonVisibleObjects = true };

            foreach (Rebar stirrup in stirrups)
            {
                GeometryElement geom = stirrup.get_Geometry(opt);
                if (geom == null) continue;

                Action<GeometryElement> extract = null;
                extract = (g) => {
                    foreach (GeometryObject obj in g)
                    {
                        if (obj is Solid s)
                        {
                            foreach (Face f in s.Faces)
                            {
                                if (f is CylindricalFace cyl && f.Reference != null)
                                {
                                    if (Math.Abs(cyl.Axis.DotProduct(dimDir)) < 0.1 && Math.Abs(cyl.Axis.DotProduct(view.ViewDirection)) < 0.1)
                                    {
                                        double pos = cyl.Origin.DotProduct(dimDir);
                                        if (isMax && pos > extremeVal) { extremeVal = pos; extremeRef = f.Reference; }
                                        if (!isMax && pos < extremeVal) { extremeVal = pos; extremeRef = f.Reference; }
                                    }
                                }
                            }
                        }
                        else if (obj is Line line && line.Reference != null)
                        {
                            if (Math.Abs(line.Direction.DotProduct(dimDir)) < 0.1 && Math.Abs(line.Direction.DotProduct(view.ViewDirection)) < 0.1)
                            {
                                double pos = line.Origin.DotProduct(dimDir);
                                if (isMax && pos > extremeVal) { extremeVal = pos; extremeRef = line.Reference; }
                                if (!isMax && pos < extremeVal) { extremeVal = pos; extremeRef = line.Reference; }
                            }
                        }
                        else if (obj is GeometryInstance inst) extract(inst.GetInstanceGeometry());
                    }
                };
                extract(geom);
            }
            return extremeRef;
        }

        private void GetSmartConcreteEdges(Document doc, ElementId hostId, View view, XYZ dimDir, List<RebarData> rebars, out PlanarFace minFace, out PlanarFace maxFace)
        {
            minFace = null; maxFace = null;
            Element host = doc.GetElement(hostId);
            if (host == null || rebars.Count == 0) return;

            Options opt = new Options { ComputeReferences = true, View = view };
            GeometryElement geom = host.get_Geometry(opt);
            if (geom == null) return;

            List<PlanarFace> faces = new List<PlanarFace>();
            Action<GeometryElement> extract = null;
            extract = (g) => {
                foreach (var obj in g)
                {
                    if (obj is Solid s) foreach (Face f in s.Faces) if (f is PlanarFace pf && Math.Abs(pf.FaceNormal.DotProduct(dimDir)) > 0.9) faces.Add(pf);
                    if (obj is GeometryInstance i) extract(i.GetInstanceGeometry());
                }
            };
            extract(geom);

            double firstPos = rebars.First().Position.DotProduct(dimDir);
            double lastPos = rebars.Last().Position.DotProduct(dimDir);
            double limit = 150.0 / 304.8;

            minFace = faces.Where(f => f.Origin.DotProduct(dimDir) < firstPos && (firstPos - f.Origin.DotProduct(dimDir)) <= limit)
                           .OrderBy(f => firstPos - f.Origin.DotProduct(dimDir)).FirstOrDefault();

            maxFace = faces.Where(f => f.Origin.DotProduct(dimDir) > lastPos && (f.Origin.DotProduct(dimDir) - lastPos) <= limit)
                           .OrderBy(f => f.Origin.DotProduct(dimDir) - lastPos).FirstOrDefault();
        }

        private List<RebarData> GetPerimeterRebars(List<RebarData> source, bool groupByY, bool getMin, double tol)
        {
            List<RebarData> result = new List<RebarData>();
            List<RebarData> pool = groupByY ? source.OrderBy(r => r.Position.Y).ToList() : source.OrderBy(r => r.Position.X).ToList();

            while (pool.Count > 0)
            {
                RebarData seed = pool.First();
                List<RebarData> group = groupByY ? pool.Where(r => Math.Abs(r.Position.Y - seed.Position.Y) < tol).ToList() : pool.Where(r => Math.Abs(r.Position.X - seed.Position.X) < tol).ToList();
                RebarData perimeterRebar = groupByY ? (getMin ? group.OrderBy(r => r.Position.X).First() : group.OrderBy(r => r.Position.X).Last()) : (getMin ? group.OrderBy(r => r.Position.Y).First() : group.OrderBy(r => r.Position.Y).Last());
                result.Add(perimeterRebar);
                if (groupByY) pool.RemoveAll(r => Math.Abs(r.Position.Y - seed.Position.Y) < tol);
                else pool.RemoveAll(r => Math.Abs(r.Position.X - seed.Position.X) < tol);
            }
            return result;
        }

        private void StaggerPerfectly(Document doc, Dimension dim, View view, XYZ pushDir, XYZ dimDir)
        {
            if (dim.Segments.Size < 2) return;
            doc.Regenerate();

            double a = (3.5 / 304.8) * view.Scale;

            var segments = dim.Segments.Cast<DimensionSegment>().OrderBy(x => x.TextPosition.DotProduct(dimDir)).ToList();
            bool isTextMoved = false;

            int[] pattern = { 3, 2, 4, 1 };

            for (int i = 0; i < segments.Count; i++)
            {
                double multiplier = (i == 0 || i == segments.Count - 1) ? 3.0 : pattern[i % pattern.Length];

                XYZ newPos = segments[i].TextPosition + pushDir * ((multiplier - 3.0) * a);

                try
                {
                    segments[i].TextPosition = newPos;
                    isTextMoved = true;
                }
                catch { }
            }

            if (isTextMoved)
            {
                Parameter leaderParam = dim.get_Parameter(BuiltInParameter.DIM_LEADER);
                if (leaderParam == null) leaderParam = dim.LookupParameter("Leader");
                if (leaderParam != null && !leaderParam.IsReadOnly) leaderParam.Set(1);
            }
        }
    }

    public class RebarSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem) => elem is Rebar;
        public bool AllowReference(Reference reference, XYZ position) => false;
    }
}