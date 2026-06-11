using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RebarDim.Models
{
    public class BeamRebarDimLogic
    {
        private class RebarRef
        {
            public Reference Ref { get; set; }
            public double CutValue { get; set; }
        }

        public void ExecuteLinearDim(UIDocument uidoc)
        {
            Document doc = uidoc.Document;
            View activeView = doc.ActiveView;

            try
            {
                IList<Reference> selectedRefs = uidoc.Selection.PickObjects(ObjectType.Element, new GreenRebarFilter(), "Quét chọn thép chủ -> Finish");
                if (selectedRefs.Count == 0) return;

                using (Transaction t = new Transaction(doc, "Auto Dim - Clean Single Line"))
                {
                    t.Start();

                    XYZ viewRight = activeView.RightDirection;
                    XYZ viewUp = activeView.UpDirection;
                    XYZ viewNormal = activeView.ViewDirection;

                    List<Rebar> rebars = new List<Rebar>();
                    ElementId hostId = ElementId.InvalidElementId;
                    XYZ centerPt = XYZ.Zero;
                    int centerCount = 0;

                    foreach (Reference r in selectedRefs)
                    {
                        if (doc.GetElement(r) is Rebar rebar)
                        {
                            rebars.Add(rebar);
                            if (hostId == ElementId.InvalidElementId) hostId = rebar.GetHostId();
                            BoundingBoxXYZ bbox = rebar.get_BoundingBox(activeView);
                            if (bbox != null)
                            {
                                centerPt += (bbox.Min + bbox.Max) / 2.0;
                                centerCount++;
                            }
                        }
                    }

                    if (rebars.Count == 0) { t.RollBack(); return; }
                    centerPt /= centerCount;

                    // =========================================================
                    // 1. RÚT XƯƠNG SỐNG LẤY HƯỚNG CHUẨN
                    // =========================================================
                    XYZ mainBarDir = XYZ.Zero;
                    foreach (var rebar in rebars)
                    {
                        var curves = rebar.GetCenterlineCurves(false, false, false, MultiplanarOption.IncludeOnlyPlanarCurves, 0);
                        if (curves != null && curves.Count > 0)
                        {
                            var longest = curves.OrderByDescending(c => c.Length).First();
                            if (longest is Line line)
                            {
                                mainBarDir = line.Direction;
                                break;
                            }
                        }
                    }

                    if (mainBarDir.IsAlmostEqualTo(XYZ.Zero))
                    {
                        TaskDialog.Show("Lỗi", "Không thể xác định hướng của thanh thép.");
                        t.RollBack();
                        return;
                    }

                    // Ép vector về mặt phẳng 2D
                    mainBarDir = (mainBarDir - mainBarDir.DotProduct(viewNormal) * viewNormal).Normalize();

                    XYZ cutLineDir = XYZ.Zero;
                    if (Math.Abs(mainBarDir.DotProduct(viewRight)) > Math.Abs(mainBarDir.DotProduct(viewUp)))
                    {
                        mainBarDir = viewRight;
                        cutLineDir = viewUp;   // Thép ngang -> Cắt dọc
                    }
                    else
                    {
                        mainBarDir = viewUp;
                        cutLineDir = viewRight; // Thép đứng -> Cắt ngang
                    }

                    // =========================================================
                    // 2. LẤY MỐC THÉP (MỖI THANH CHỈ LẤY ĐÚNG 1 ĐIỂM)
                    // =========================================================
                    List<RebarRef> validRefs = new List<RebarRef>();
                    foreach (var rebar in rebars)
                    {
                        Options opt = new Options { ComputeReferences = true, View = activeView, IncludeNonVisibleObjects = true };
                        GeometryElement geom = rebar.get_Geometry(opt);
                        if (geom == null) continue;

                        ExtractSingleRebarRef(geom, mainBarDir, cutLineDir, validRefs);
                    }

                    if (validRefs.Count == 0)
                    {
                        TaskDialog.Show("Thông Báo", "Không tìm thấy điểm mốc trên thép.\nHãy bật [WF] (Wireframe) để nhìn xuyên khối bê tông và thử lại.");
                        t.RollBack();
                        return;
                    }

                    // Lọc trùng (Dung sai 20mm để gộp các thanh thép nối chồng lên nhau thành 1 mốc)
                    double tol = 20.0 / 304.8;
                    List<RebarRef> uniqueRefs = new List<RebarRef>();
                    foreach (var pt in validRefs)
                    {
                        if (!uniqueRefs.Any(u => Math.Abs(u.CutValue - pt.CutValue) < tol))
                        {
                            uniqueRefs.Add(pt);
                        }
                    }
                    uniqueRefs = uniqueRefs.OrderBy(x => x.CutValue).ToList();

                    // =========================================================
                    // 3. LẤY MỐC BÊ TÔNG 2 BÊN
                    // =========================================================
                    Reference minEdgeRef = null;
                    Reference maxEdgeRef = null;
                    if (hostId != ElementId.InvalidElementId)
                    {
                        Element host = doc.GetElement(hostId);
                        Options opt = new Options { ComputeReferences = true, View = activeView, IncludeNonVisibleObjects = true };
                        GeometryElement geom = host.get_Geometry(opt);
                        if (geom != null)
                        {
                            List<PlanarFace> hostFaces = new List<PlanarFace>();
                            ExtractConcreteFaces(geom, mainBarDir, viewNormal, hostFaces);
                            if (hostFaces.Count > 0)
                            {
                                var sortedFaces = hostFaces.OrderBy(f => f.Origin.DotProduct(cutLineDir)).ToList();
                                minEdgeRef = sortedFaces.First().Reference;
                                maxEdgeRef = sortedFaces.Last().Reference;
                            }
                        }
                    }

                    // =========================================================
                    // 4. KÉO DIM
                    // =========================================================
                    ReferenceArray finalRefArray = new ReferenceArray();
                    if (minEdgeRef != null) finalRefArray.Append(minEdgeRef);
                    foreach (var r in uniqueRefs) finalRefArray.Append(r.Ref);
                    if (maxEdgeRef != null) finalRefArray.Append(maxEdgeRef);

                    // CHỐT CHẶN: Nếu chỉ có 1 điểm mốc thì không thể Dim
                    if (finalRefArray.Size < 2)
                    {
                        TaskDialog.Show("Thông báo", "Chỉ tìm thấy 1 điểm mốc, không đủ để tạo đường Dim (Cần ít nhất 2).\nĐảm bảo bạn đã quét chọn nhiều hơn 1 thanh thép.");
                        t.RollBack();
                        return;
                    }

                    // KHẮC PHỤC LỖI "IM RE": Ép tọa độ CenterPt phải dính sát vào mặt phẳng màn hình
                    double distToPlane = (centerPt - activeView.Origin).DotProduct(viewNormal);
                    centerPt = centerPt - distToPlane * viewNormal;

                    Line cutLine = Line.CreateUnbound(centerPt, cutLineDir);
                    doc.Create.NewDimension(activeView, cutLine, finalRefArray);

                    t.Commit();
                }
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException) { }
            catch (Exception ex)
            {
                // Mở khóa thông báo lỗi chi tiết để không bao giờ bị "im re" nữa
                TaskDialog.Show("Lỗi Hệ Thống", ex.Message + "\n\n" + ex.StackTrace);
            }
        }

        // --- HÀM MỚI: TÌM THẤY 1 MỐC LÀ DỪNG LUÔN, KHÔNG QUÉT NỮA ---
        private void ExtractSingleRebarRef(GeometryElement geom, XYZ mainBarDir, XYZ cutLineDir, List<RebarRef> data)
        {
            Stack<GeometryObject> stack = new Stack<GeometryObject>();
            foreach (var go in geom) stack.Push(go);

            while (stack.Count > 0)
            {
                GeometryObject obj = stack.Pop();
                if (obj is Solid s && s.Faces.Size > 0)
                {
                    foreach (Face f in s.Faces)
                    {
                        if (f.Reference == null) continue;
                        if (f is CylindricalFace cyl)
                        {
                            if (Math.Abs(Math.Abs(cyl.Axis.DotProduct(mainBarDir)) - 1.0) < 0.1)
                            {
                                data.Add(new RebarRef { Ref = f.Reference, CutValue = cyl.Origin.DotProduct(cutLineDir) });
                                return; // CHỐT: TÌM THẤY LÀ TRẢ VỀ LUÔN, KHÔNG LẤY THÊM
                            }
                        }
                        else if (f is PlanarFace pf)
                        {
                            if (Math.Abs(Math.Abs(pf.FaceNormal.DotProduct(cutLineDir)) - 1.0) < 0.1)
                            {
                                data.Add(new RebarRef { Ref = f.Reference, CutValue = pf.Origin.DotProduct(cutLineDir) });
                                return;
                            }
                        }
                    }
                }
                else if (obj is Line line && line.Reference != null)
                {
                    if (Math.Abs(Math.Abs(line.Direction.DotProduct(mainBarDir)) - 1.0) < 0.1)
                    {
                        XYZ mid = line.Evaluate(0.5, true);
                        data.Add(new RebarRef { Ref = line.Reference, CutValue = mid.DotProduct(cutLineDir) });
                        return;
                    }
                }
                else if (obj is GeometryInstance inst)
                {
                    GeometryElement instGeom = inst.GetInstanceGeometry();
                    if (instGeom != null) foreach (var go in instGeom) stack.Push(go);
                }
            }
        }

        private void ExtractConcreteFaces(GeometryElement geom, XYZ mainBarDir, XYZ viewNormal, List<PlanarFace> faces)
        {
            Stack<GeometryObject> stack = new Stack<GeometryObject>();
            foreach (var go in geom) stack.Push(go);

            while (stack.Count > 0)
            {
                GeometryObject obj = stack.Pop();
                if (obj is Solid s && s.Faces.Size > 0)
                {
                    foreach (Face f in s.Faces)
                    {
                        if (f is PlanarFace pf && f.Reference != null)
                        {
                            if (Math.Abs(pf.FaceNormal.DotProduct(mainBarDir)) < 0.1 &&
                                Math.Abs(pf.FaceNormal.DotProduct(viewNormal)) < 0.1)
                            {
                                faces.Add(pf);
                            }
                        }
                    }
                }
                else if (obj is GeometryInstance inst)
                {
                    GeometryElement instGeom = inst.GetInstanceGeometry();
                    if (instGeom != null) foreach (var go in instGeom) stack.Push(go);
                }
            }
        }
    }

    public class GreenRebarFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem) => elem is Rebar;
        public bool AllowReference(Reference reference, XYZ position) => false;
    }
}