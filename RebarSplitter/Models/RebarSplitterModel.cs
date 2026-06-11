using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RebarSplitter.Models;

public class RebarSelectionFilter : ISelectionFilter
{
    public bool AllowElement(Element elem) => elem is Rebar;
    public bool AllowReference(Reference reference, XYZ position) => false;
}

public class RebarSplitterModel
{
    private readonly UIDocument _uiDoc;
    private readonly Document _doc;

    private List<ElementId> _originalRebarIds = new();
    private List<ElementId> _previewRebarIds = new();

    public double TotalLengthMm { get; private set; }
    public string ShapeType { get; private set; }
    public int ShapeDirection { get; private set; } = 1;

    public RebarSplitterModel(UIDocument uiDoc)
    {
        _uiDoc = uiDoc;
        _doc = uiDoc.Document;
    }

    public bool PickTarget()
    {
        try
        {
            var refObjs = _uiDoc.Selection.PickObjects(ObjectType.Element, new RebarSelectionFilter(), "Quét chọn các mảng thép để cắt (Nhấn nút Finish góc trên trái khi xong)");
            if (refObjs == null || refObjs.Count == 0) return false;

            _originalRebarIds = refObjs.Select(r => r.ElementId).ToList();

            if (_doc.GetElement(_originalRebarIds.First()) is not Rebar firstRebar) return false;
            var curves = firstRebar.GetCenterlineCurves(false, true, true, MultiplanarOption.IncludeOnlyPlanarCurves, 0);

            double totalLengthFeet = curves.Sum(c => c.Length);
            TotalLengthMm = Math.Round(totalLengthFeet * 304.8, 0);

            // TÌM RA ĐOẠN DÀI NHẤT ĐỂ PHÂN BIỆT THÉP THẲNG VÀ THÉP CHỮ L (Bỏ qua móc hook)
            double maxCurveLen = curves.Max(c => c.Length);

            if (maxCurveLen / totalLengthFeet > 0.8) // Nếu đoạn thẳng chính chiếm >80% chiều dài
            {
                ShapeType = "Straight"; // Chắc chắn là thép thẳng
                ShapeDirection = 1;
            }
            else
            {
                ShapeType = "LShape"; // Thép bẻ góc thật sự
                ShapeDirection = curves.First().Length > curves.Last().Length ? -1 : 1;
            }

            return true;
        }
        catch { return false; }
    }

    public void UpdatePreview(int mode, double lapMm, double gapMm, int offsetDirection, double cutLengthMm)
    {
        if (_originalRebarIds.Count == 0) return;

        using Transaction t = new Transaction(_doc, "Update Preview");
        FailureHandlingOptions options = t.GetFailureHandlingOptions();
        options.SetFailuresPreprocessor(new Utils.WarningSwallower());
        t.SetFailureHandlingOptions(options);

        try
        {
            t.Start();
            if (_previewRebarIds.Count > 0) _doc.Delete(_previewRebarIds);
            _previewRebarIds.Clear();

            double cutLengthFeet = cutLengthMm / 304.8;
            double lapFeet = lapMm / 304.8;
            double gapFeet = gapMm / 304.8;

            OverrideGraphicSettings ogsRed = new OverrideGraphicSettings().SetProjectionLineColor(new Color(255, 0, 0));
            OverrideGraphicSettings ogsBlue = new OverrideGraphicSettings().SetProjectionLineColor(new Color(0, 0, 255));
            OverrideGraphicSettings ogsGhost = new OverrideGraphicSettings().SetProjectionLineColor(new Color(192, 192, 192));

            foreach (var origId in _originalRebarIds)
            {
                if (_doc.GetElement(origId) is not Rebar originalRebar) continue;

                var barType = (RebarBarType)_doc.GetElement(originalRebar.GetTypeId());
                var normal = originalRebar.GetShapeDrivenAccessor().Normal;
                var originalCurves = originalRebar.GetCenterlineCurves(false, true, true, MultiplanarOption.IncludeOnlyPlanarCurves, 0);
                double barDiameterFeet = barType.BarModelDiameter;

                List<Curve> curves1 = new List<Curve>();
                List<Curve> curves2 = new List<Curve>();
                double accumulatedLength = 0;
                bool splitFound = false;

                for (int i = 0; i < originalCurves.Count; i++)
                {
                    Curve c = originalCurves[i];
                    double curveLength = c.Length;

                    if (!splitFound && (accumulatedLength + curveLength > cutLengthFeet - 0.01))
                    {
                        splitFound = true;
                        double localDist = cutLengthFeet - accumulatedLength;
                        if (localDist < 0) localDist = 0;

                        if (c is Line line)
                        {
                            XYZ p0 = line.GetEndPoint(0);
                            XYZ p1 = line.GetEndPoint(1);
                            XYZ dir = line.Direction;
                            XYZ splitPt = p0 + dir * localDist;

                            XYZ pCut1 = splitPt;
                            XYZ pCut2 = splitPt;

                            if (mode == 1 || mode == 2)
                            {
                                pCut1 = splitPt + dir * (lapFeet / 2);
                                pCut2 = splitPt - dir * (lapFeet / 2);
                            }
                            else if (mode == 3)
                            {
                                pCut1 = splitPt - dir * (gapFeet / 2);
                                pCut2 = splitPt + dir * (gapFeet / 2);
                            }

                            if (p0.DistanceTo(pCut1) > 0.001) curves1.Add(Line.CreateBound(p0, pCut1));
                            if (pCut2.DistanceTo(p1) > 0.001) curves2.Add(Line.CreateBound(pCut2, p1));
                        }
                        else
                        {
                            curves1.Add(c.Clone());
                            curves2.Add(c.Clone());
                        }
                    }
                    else
                    {
                        if (!splitFound) curves1.Add(c.Clone());
                        else curves2.Add(c.Clone());
                    }
                    accumulatedLength += curveLength;
                }

                if (curves1.Count == 0 || curves2.Count == 0) continue;

                XYZ moveVectorForSingle = XYZ.Zero;

                if (mode == 1)
                {
                    // LẤY ĐOẠN DÀI NHẤT LÀM CHUẨN ĐỂ ĐỊNH HƯỚNG
                    Curve mainCurve = curves1.OrderByDescending(c => c.Length).First();
                    XYZ segmentDir = (mainCurve.GetEndPoint(1) - mainCurve.GetEndPoint(0)).Normalize();

                    XYZ viewUp = _doc.ActiveView.UpDirection;
                    XYZ viewRight = _doc.ActiveView.RightDirection;
                    XYZ viewOut = -_doc.ActiveView.ViewDirection;

                    XYZ inPlaneDir = viewOut.CrossProduct(segmentDir).Normalize();

                    // ÉP HƯỚNG LUÔN LÊN TRÊN HOẶC SANG TRÁI MÀN HÌNH
                    if (Math.Abs(inPlaneDir.DotProduct(viewUp)) > Math.Abs(inPlaneDir.DotProduct(viewRight)))
                    {
                        if (inPlaneDir.DotProduct(viewUp) < 0) inPlaneDir = -inPlaneDir;
                    }
                    else
                    {
                        if (inPlaneDir.DotProduct(viewRight) > 0) inPlaneDir = -inPlaneDir;
                    }

                    XYZ outOfPlaneDir = viewOut; // Hướng trục Z (Đè lên nhau)

                    bool isSet = originalRebar.LayoutRule != RebarLayoutRule.Single;
                    double inPlaneOffset = barDiameterFeet;
                    double outOfPlaneOffset = barDiameterFeet * 1.2;

                    // MAPPING KHỚP 100% VỚI NÚT BẤM VÀ GIAO DIỆN UI
                    XYZ moveVector = offsetDirection switch
                    {
                        0 => inPlaneDir * inPlaneOffset,        // TRÁI (0): Tách ra (Nhảy lên trên / sang trái)
                        1 => -inPlaneDir * inPlaneOffset,       // PHẢI (1): Tách ra (Nhảy xuống dưới / sang phải)
                        2 => outOfPlaneDir * outOfPlaneOffset,  // TRÊN (2): Đè khít lên nhau 2D (Trục Z)
                        3 => -outOfPlaneDir * outOfPlaneOffset, // DƯỚI (3): Đè khít lên nhau 2D (Trục Z)
                        _ => XYZ.Zero
                    };

                    if (!moveVector.IsZeroLength())
                    {
                        if (isSet)
                        {
                            for (int j = 0; j < curves2.Count; j++)
                                curves2[j] = curves2[j].CreateTransformed(Transform.CreateTranslation(moveVector));
                        }
                        else
                        {
                            moveVectorForSingle = moveVector;
                        }
                    }
                }

                var rebar1 = Rebar.CreateFromCurves(_doc, RebarStyle.Standard, barType, null, null, _doc.GetElement(originalRebar.GetHostId()), normal, curves1, RebarHookOrientation.Left, RebarHookOrientation.Left, true, true);
                var rebar2 = Rebar.CreateFromCurves(_doc, RebarStyle.Standard, barType, null, null, _doc.GetElement(originalRebar.GetHostId()), normal, curves2, RebarHookOrientation.Left, RebarHookOrientation.Left, true, true);

                CopyRebarLayout(originalRebar, rebar1);
                CopyRebarLayout(originalRebar, rebar2);

                if (!moveVectorForSingle.IsZeroLength())
                {
                    ElementTransformUtils.MoveElement(_doc, rebar2.Id, moveVectorForSingle);
                }

                _previewRebarIds.Add(rebar1.Id);
                _previewRebarIds.Add(rebar2.Id);

                _doc.ActiveView.SetElementOverrides(rebar1.Id, ogsRed);
                _doc.ActiveView.SetElementOverrides(rebar2.Id, ogsBlue);
                _doc.ActiveView.SetElementOverrides(origId, ogsGhost);
            }

            t.Commit();
            _uiDoc.RefreshActiveView();
        }
        catch (Exception)
        {
            if (t.HasStarted()) t.RollBack();
        }
    }

    private void CopyRebarLayout(Rebar original, Rebar target)
    {
        try
        {
            RebarLayoutRule rule = original.LayoutRule;
            if (rule == RebarLayoutRule.Single) return;

            var origAcc = original.GetShapeDrivenAccessor();
            var targetAcc = target.GetShapeDrivenAccessor();

            bool barsOnNormalSide = true;
            bool includeFirst = true;
            bool includeLast = true;

            try { includeFirst = original.IncludeFirstBar; } catch { }
            try { includeLast = original.IncludeLastBar; } catch { }

            double arrayLength = 10.0;
            try { arrayLength = origAcc.ArrayLength; } catch { }

            if (rule == RebarLayoutRule.FixedNumber)
                targetAcc.SetLayoutAsFixedNumber(original.Quantity, arrayLength, barsOnNormalSide, includeFirst, includeLast);
            else if (rule == RebarLayoutRule.MaximumSpacing)
                targetAcc.SetLayoutAsMaximumSpacing(original.MaxSpacing, arrayLength, barsOnNormalSide, includeFirst, includeLast);
            else if (rule == RebarLayoutRule.NumberWithSpacing)
                targetAcc.SetLayoutAsNumberWithSpacing(original.Quantity, original.MaxSpacing, barsOnNormalSide, includeFirst, includeLast);
            else if (rule == RebarLayoutRule.MinimumClearSpacing)
                targetAcc.SetLayoutAsMinimumClearSpacing(original.MaxSpacing, arrayLength, barsOnNormalSide, includeFirst, includeLast);
        }
        catch { }
    }

    public void FinalizeSplit()
    {
        if (_originalRebarIds.Count == 0 || _previewRebarIds.Count == 0) return;

        using Transaction t = new Transaction(_doc, "Commit Rebar Split");
        FailureHandlingOptions options = t.GetFailureHandlingOptions();
        options.SetFailuresPreprocessor(new Utils.WarningSwallower());
        options.SetClearAfterRollback(true);
        t.SetFailureHandlingOptions(options);

        try
        {
            t.Start();
            _doc.Delete(_originalRebarIds);
            foreach (var id in _previewRebarIds) _doc.ActiveView.SetElementOverrides(id, new OverrideGraphicSettings());
            t.Commit();
        }
        catch (Exception)
        {
            if (t.HasStarted() && t.GetStatus() != TransactionStatus.Committed) t.RollBack();
        }
        finally
        {
            _originalRebarIds.Clear();
            _previewRebarIds.Clear();
        }
    }

    public void CancelSplit()
    {
        if (_originalRebarIds.Count == 0) return;
        using Transaction t = new Transaction(_doc, "Cancel Rebar Split");
        t.Start();
        if (_previewRebarIds.Count > 0) _doc.Delete(_previewRebarIds);
        foreach (var id in _originalRebarIds) _doc.ActiveView.SetElementOverrides(id, new OverrideGraphicSettings());
        t.Commit();
        _originalRebarIds.Clear();
        _previewRebarIds.Clear();
    }
}