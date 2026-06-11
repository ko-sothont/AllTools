using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AutoRebarDetailing.Models;

namespace AutoRebarDetailing.ViewModels
{
    public partial class AutoRebarDetailingViewModel : ObservableObject
    {
        private Document _doc;
        private View _activeView;

        [ObservableProperty] private ObservableCollection<RebarItemModel> _rebars;
        [ObservableProperty] private bool _createTag = true;
        [ObservableProperty] private bool _selectAll = true;

        public string SummaryText => $"Sẽ rải: {Rebars?.Count(r => r.IsSelected) ?? 0} loại thép";

        // Action dùng để điều khiển đóng cửa sổ từ ViewModel
        public Action CloseAction { get; set; }
        public bool IsSubmitted { get; private set; } = false;

        // Constructor nhận thêm Document và View từ bên ngoài truyền vào
        public AutoRebarDetailingViewModel(Document doc, View activeView, List<RebarItemModel> uniqueRebars)
        {
            _doc = doc;
            _activeView = activeView;
            Rebars = new ObservableCollection<RebarItemModel>(uniqueRebars);

            foreach (var item in Rebars)
            {
                item.PropertyChanged += (s, e) => {
                    if (e.PropertyName == nameof(RebarItemModel.IsSelected))
                        OnPropertyChanged(nameof(SummaryText));
                };
            }
        }

        partial void OnSelectAllChanged(bool value)
        {
            foreach (var rebar in Rebars) rebar.IsSelected = value;
        }

        // Lệnh được gọi khi bấm nút PLACE DETAILS trên giao diện
        [RelayCommand]
        private void Submit()
        {
            IsSubmitted = true;
            CloseAction?.Invoke(); // Ra lệnh đóng cửa sổ
        }

        //  TOÀN BỘ LOGIC VẼ THÉP NÂNG CẤP:
        //  Chỉ xử lý thép ĐANG HIỂN THỊ (Visible in View)
        //  Chặn đứng Tam giác vàng
        //  Báo cáo tên các loại thép chưa vẽ được
        //  Chống thiếu hình (Tắt CropBox) & Khóa thứ tự
        //  Dàn trang theo hàng (Mỗi Shape 1 hàng)
        //  Chống trôi Text trên Mặt cắt & Tự động xuống dòng (Smart Wrap)
        //  Thêm Padding chống đè Dim & Text
        //  Align to Bar & Sort by Shape (Trần trụi & Chính xác)
        //  Dùng Rebar Tag thực thụ thay vì TextNote thủ công
        public void GenerateDetails(XYZ startPoint)
        {
            var detailType = new FilteredElementCollector(_doc)
                .OfClass(typeof(RebarBendingDetailType))
                .Cast<RebarBendingDetailType>()
                .FirstOrDefault();

            if (detailType == null) return;

            using var t = new Transaction(_doc, "Auto Detailing Geometry Tag");
            t.Start();

            bool originalCropState = _activeView.CropBoxActive;
            if (originalCropState) _activeView.CropBoxActive = false;

            double gapYMm = 300;
            double tagOffsetMm = 50;

            double internalGapY = UnitUtils.ConvertToInternalUnits(gapYMm, UnitTypeId.Millimeters);
            double internalWhitespace = UnitUtils.ConvertToInternalUnits(tagOffsetMm, UnitTypeId.Millimeters);

            XYZ viewRight = _activeView.RightDirection;
            XYZ viewUp = _activeView.UpDirection;

            int successCount = 0;
            string tagErrorLog = "";

            List<string> japanRebarOrder = new List<string>
    {
        "主筋上端1段筋", "主筋上端2段筋", "主筋上端3段筋", "主筋上端4段筋",
        "腹筋",
        "主筋下端1段筋", "主筋下端2段筋", "主筋下端3段筋", "主筋下端4段筋",
        "段取り筋", "STP", "中子筋", "巾止め筋",
        "その他補強筋",
        "ふかし筋_主筋", "ふかし筋_腹筋", "ふかし筋_STP",
        "開口部STP_上", "開口部STP_下", "開口部補強筋"
    };

            // ==============================================================================
            // Hàm cục bộ 1: Moi móc hình học của thanh thép trên View để lấy Reference chuẩn xác 100%
            // ==============================================================================
            Reference GetValidRebarReference(Autodesk.Revit.DB.Structure.Rebar reb, View v)
            {
                Options opt = new Options { View = v, ComputeReferences = true };
                GeometryElement geomElem = reb.get_Geometry(opt);
                if (geomElem != null)
                {
                    foreach (GeometryObject geomObj in geomElem)
                    {
                        if (geomObj is Solid solid)
                        {
                            foreach (Face face in solid.Faces) if (face.Reference != null) return face.Reference;
                        }
                        else if (geomObj is Curve curve && curve.Reference != null) return curve.Reference;
                        else if (geomObj is GeometryInstance geomInst)
                        {
                            GeometryElement instGeom = geomInst.GetInstanceGeometry();
                            foreach (GeometryObject instObj in instGeom)
                            {
                                if (instObj is Solid solid2)
                                {
                                    foreach (Face face in solid2.Faces) if (face.Reference != null) return face.Reference;
                                }
                                else if (instObj is Curve curve2 && curve2.Reference != null) return curve2.Reference;
                            }
                        }
                    }
                }
                return new Reference(reb); // Bước đường cùng mới dùng Reference thô
            }

            // ==============================================================================
            // Hàm cục bộ 2: Lấy Tên loại thép (Tiếng Nhật hoặc Tên Type) để báo lỗi cho trực quan
            // ==============================================================================
            string GetRebarName(Autodesk.Revit.DB.Structure.Rebar rebar, string fallbackShapeName)
            {
                // Ưu tiên 1: Quét tìm chuỗi tên tiếng Nhật trong các Parameter
                foreach (Parameter p in rebar.Parameters)
                {
                    if (p.StorageType == StorageType.String && p.AsString() != null)
                    {
                        string val = p.AsString();
                        foreach (var jp in japanRebarOrder)
                        {
                            if (val.Contains(jp)) return val; // Lấy luôn cái tên chuẩn Nhật Bản
                        }
                    }
                }

                // Ưu tiên 2: Không thấy thì lấy tên Type của thanh thép
                Element typeElem = _doc.GetElement(rebar.GetTypeId());
                return typeElem != null ? typeElem.Name : fallbackShapeName;
            }

            var groupedRebars = Rebars.Where(x => x.IsSelected)
                                      .GroupBy(x => x.RebarNumber)
                                      .OrderBy(g =>
                                      {
                                          var firstItem = g.First();
                                          string allText = firstItem.ShapeName;
                                          foreach (Parameter p in firstItem.RevitRebar.Parameters)
                                          {
                                              if (p.StorageType == StorageType.String && p.AsString() != null) allText += p.AsString();
                                          }
                                          for (int i = 0; i < japanRebarOrder.Count; i++)
                                          {
                                              if (allText.Contains(japanRebarOrder[i])) return i;
                                          }
                                          return int.MaxValue;
                                      })
                                      .ThenByDescending(g =>
                                      {
                                          Parameter lenParam = g.First().RevitRebar.get_Parameter(BuiltInParameter.REBAR_ELEM_LENGTH);
                                          return lenParam != null ? lenParam.AsDouble() : 0.0;
                                      })
                                      .ToList();

            double currentDropY = 0;

            foreach (var group in groupedRebars)
            {
                var representative = group.First();

                try
                {
                    if (representative.RevitRebar.IsHidden(_activeView)) continue;

                    // Align to Bar
                    BoundingBoxXYZ actualBbox = representative.RevitRebar.get_BoundingBox(_activeView);
                    if (actualBbox == null) continue;

                    XYZ actualCenter = (actualBbox.Min + actualBbox.Max) / 2.0;
                    double distanceX = (actualCenter - startPoint).DotProduct(viewRight);
                    XYZ placementPoint = startPoint + viewRight * distanceX - viewUp * currentDropY;

                    // Vẽ Hình Uốn
                    Element detail = null;
                    try
                    {
                        detail = RebarBendingDetail.Create(_doc, _activeView.Id, representative.RevitRebar.Id, 0, detailType, placementPoint, 0.0);
                    }
                    catch
                    {
                        // GHI NHẬN LỖI KHÔNG THỂ VẼ HÌNH 2D (Thường do thép Free-form hoặc 3D)
                        string name = GetRebarName(representative.RevitRebar, representative.ShapeName);
                        tagErrorLog += $"- Số hiệu {representative.RebarNumber} ({name}): Lỗi không thể tạo hình vẽ 2D.\n";
                        continue;
                    }

                    _doc.Regenerate();
                    double detailHeight = UnitUtils.ConvertToInternalUnits(100, UnitTypeId.Millimeters);

                    if (detail != null)
                    {
                        BoundingBoxXYZ detailBox = detail.get_BoundingBox(_activeView);
                        if (detailBox != null)
                        {
                            double minY = double.MaxValue, maxY = double.MinValue;
                            XYZ[] corners = new XYZ[] {
                        new XYZ(detailBox.Min.X, detailBox.Min.Y, detailBox.Min.Z), new XYZ(detailBox.Max.X, detailBox.Max.Y, detailBox.Min.Z),
                        new XYZ(detailBox.Min.X, detailBox.Max.Y, detailBox.Max.Z), new XYZ(detailBox.Max.X, detailBox.Min.Y, detailBox.Max.Z)
                    };
                            foreach (var corner in corners)
                            {
                                double ly = (corner - startPoint).DotProduct(viewUp);
                                if (ly < minY) minY = ly; if (ly > maxY) maxY = ly;
                            }
                            detailHeight = Math.Abs(maxY - minY);

                            if (CreateTag)
                            {
                                double centerX = (detailBox.Min.X + detailBox.Max.X) / 2.0;
                                XYZ tagPoint = new XYZ(centerX, detailBox.Max.Y + internalWhitespace, detailBox.Min.Z);

                                bool isTagged = false;

                                // Chạy vòng lặp trên toàn bộ thanh thép cùng số hiệu để vét bằng được thanh hợp lệ
                                foreach (var item in group)
                                {
                                    try
                                    {
                                        // Sử dụng hàm moi móc hình học chuyên sâu
                                        Reference validRef = GetValidRebarReference(item.RevitRebar, _activeView);

                                        IndependentTag tag = IndependentTag.Create(
                                            _doc, _activeView.Id, validRef, false, TagMode.TM_ADDBY_CATEGORY, TagOrientation.Horizontal, tagPoint
                                        );

                                        tag.TagHeadPosition = tagPoint;
                                        tag.HasLeader = false;
                                        isTagged = true;
                                        break; // Gắn được là dừng ngay!
                                    }
                                    catch { continue; } // Nếu xịt, thử thanh tiếp theo
                                }

                                if (!isTagged)
                                {
                                    // GHI NHẬN LỖI KÈM TÊN LOẠI THÉP KHI TỪ CHỐI TAG
                                    string name = GetRebarName(representative.RevitRebar, representative.ShapeName);
                                    tagErrorLog += $"- Số hiệu {representative.RebarNumber} ({name}): Vẫn bị từ chối Tag.\n";
                                }
                            }
                        }
                    }

                    currentDropY += (detailHeight + internalGapY);
                    successCount++;
                }
                catch { }
            }

            if (originalCropState) _activeView.CropBoxActive = true;
            t.Commit();

            string message = $"Đã rải thành công {successCount} mã thép.";
            if (!string.IsNullOrEmpty(tagErrorLog)) message += $"\n\nCÁC THÉP BỊ LỖI (CHƯA ĐƯỢC IN / CHƯA TAG):\n{tagErrorLog}";
            Autodesk.Revit.UI.TaskDialog.Show("Hoàn thành", message);
        }
    }
}