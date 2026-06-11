using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Threading; // Thêm thư viện này
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Nice3point.Revit.Toolkit.External.Handlers;
using TopoPointCopier.Models;
using TopoPointCopier.Services;
using TopoPointCopier.Utils;

namespace TopoPointCopier.ViewModels;

public partial class TopoPointCopierViewModel : ObservableObject
{
    private readonly UIDocument _uiDoc;
    private readonly Document _doc;
    private readonly ITopoService _topoService;
    private readonly ActionEventHandler _handler;

    // 1. THÊM BIẾN NÀY ĐỂ QUẢN LÝ LUỒNG UI TRONG REVIT
    private readonly Dispatcher _dispatcher;

    public Action CloseAction { get; set; }
    public Action HideAction { get; set; }
    public Action ShowAction { get; set; }

    [ObservableProperty]
    private TopoSettings _settings;

    private TopoItem _selectedTargetTopo;
    public TopoItem SelectedTargetTopo
    {
        get => _selectedTargetTopo;
        set => SetProperty(ref _selectedTargetTopo, value);
    }

    public ObservableCollection<TopoItem> SourceTopos { get; set; } = new ObservableCollection<TopoItem>();

    public TopoPointCopierViewModel(UIDocument uiDoc, TopoSettings settings, ActionEventHandler handler)
    {
        _uiDoc = uiDoc;
        _doc = uiDoc.Document;
        _settings = settings;
        _handler = handler;

        // 2. BẮT LẤY LUỒNG GIAO DIỆN HIỆN TẠI VÀO BIẾN NÀY
        _dispatcher = Dispatcher.CurrentDispatcher;

#if REVIT2024_OR_GREATER
        _topoService = new ToposolidService();
#else
        _topoService = new TopographySurfaceService();
#endif
    }

    [RelayCommand]
    private void PickTarget()
    {
        HideAction?.Invoke();

        _handler.Raise(app =>
        {
            try
            {
                var refTarget = _uiDoc.Selection.PickObject(ObjectType.Element, new TopoSelectionFilter(), "Chọn 1 Topo Đích - Nhấn ESC để hủy");

                // 3. SỬ DỤNG _dispatcher THAY CHO Application.Current
                _dispatcher.Invoke(() => {
                    SelectedTargetTopo = new TopoItem(_doc.GetElement(refTarget));
                });
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException) { }
            catch (Exception ex) // BẮT MỌI LỖI ĐỂ TRÁNH CRASH NGẦM
            {
                _dispatcher.Invoke(() => MessageBox.Show($"Lỗi khi Pick Đích:\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error));
            }
            finally
            {
                _dispatcher.Invoke(() => ShowAction?.Invoke());
            }
        });
    }

    [RelayCommand]
    private void PickSources()
    {
        HideAction?.Invoke();

        _handler.Raise(app =>
        {
            try
            {
                var refSources = _uiDoc.Selection.PickObjects(ObjectType.Element, new TopoSelectionFilter(), "Quét chọn các Topo Nguồn -> Nhấn Finish khi xong");

                _dispatcher.Invoke(() => {
                    SourceTopos.Clear();
                    foreach (var r in refSources)
                    {
                        if (SelectedTargetTopo != null && r.ElementId == SelectedTargetTopo.Element.Id) continue;
                        SourceTopos.Add(new TopoItem(_doc.GetElement(r)));
                    }
                });
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException) { }
            catch (Exception ex)
            {
                _dispatcher.Invoke(() => MessageBox.Show($"Lỗi khi Pick Nguồn:\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error));
            }
            finally
            {
                _dispatcher.Invoke(() => ShowAction?.Invoke());
            }
        });
    }

    [RelayCommand]
    private void ExecuteCopy()
    {
        if (SelectedTargetTopo == null)
        {
            MessageBox.Show("Vui lòng chọn Topo Đích!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!SourceTopos.Any())
        {
            MessageBox.Show("Vui lòng chọn ít nhất 1 Topo Nguồn!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _handler.Raise(app =>
        {
            try
            {
                var targetBoundary = _topoService.GetBoundaryPolygon(SelectedTargetTopo.Element);
                var targetExistingPoints = _topoService.GetPoints(SelectedTargetTopo.Element);

                var pointsToAdd = new List<XYZ>();
                int skippedDuplicateCount = 0;
                int outOfBoundsCount = 0;

                foreach (var sourceItem in SourceTopos)
                {
                    var sourcePoints = _topoService.GetPoints(sourceItem.Element);
                    foreach (XYZ pt in sourcePoints)
                    {
                        if (GeometryHelper.IsPointInsideOrOnBoundary(pt, targetBoundary, Settings.BoundaryTolerance, Settings.IncludeBoundaryPoints))
                        {
                            bool isDuplicateXY = targetExistingPoints.Any(tp =>
                                Math.Abs(tp.X - pt.X) <= Settings.BoundaryTolerance &&
                                Math.Abs(tp.Y - pt.Y) <= Settings.BoundaryTolerance);

                            if (isDuplicateXY && !Settings.ReplaceExistingPoints)
                            {
                                skippedDuplicateCount++;
                                continue;
                            }
                            pointsToAdd.Add(pt);
                        }
                        else
                        {
                            outOfBoundsCount++;
                        }
                    }
                }

                _dispatcher.Invoke(() => {
                    if (pointsToAdd.Any())
                    {
                        _topoService.AddPointsToTopo(SelectedTargetTopo.Element, pointsToAdd, _doc);
                        MessageBox.Show($"Đã sao chép {pointsToAdd.Count} điểm thành công!", "Hoàn tất", MessageBoxButton.OK, MessageBoxImage.Information);
                        CloseAction?.Invoke();
                    }
                    else
                    {
                        MessageBox.Show("Không có điểm nào hợp lệ để sao chép.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                });
            }
            catch (Exception ex)
            {
                _dispatcher.Invoke(() => {
                    MessageBox.Show($"Lỗi tính toán:\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                });
            }
        });
    }

    [RelayCommand]
    private void Cancel() => CloseAction?.Invoke();
}