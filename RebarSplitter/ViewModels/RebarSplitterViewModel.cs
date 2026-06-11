using System;
using Autodesk.Revit.DB.Mechanical;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RebarSplitter.Models;
using RebarSplitter.Utils;

namespace RebarSplitter.ViewModels;

public partial class RebarSplitterViewModel : ObservableObject
{
    private readonly RebarSplitterModel _model;
    private readonly RevitEventWrapper _eventWrapper;

    public Action CloseAction { get; set; }
    public Action HideAction { get; set; }
    public Action ShowAction { get; set; }
    public bool IsConfirmed { get; set; } = false;

    [ObservableProperty] private int _selectedMode = 1;
    [ObservableProperty] private double _lapLength = 1000.0;
    [ObservableProperty] private double _gapLength = 100.0;
    [ObservableProperty] private int _offsetDirection = 0;
    [ObservableProperty] private double _cutLength = 3000.0;

    // Biến nhận từ dữ liệu thật của mô hình Revit
    [ObservableProperty] private double _totalLength = 11700.0;
    [ObservableProperty] private string _shapeType = "Straight"; // "Straight" hoặc "LShape"
    [ObservableProperty] private int _shapeDirection = 1;
    public RebarSplitterViewModel(RebarSplitterModel model, RevitEventWrapper eventWrapper)
    {
        _model = model;
        _eventWrapper = eventWrapper;

        // Đọc thông số thực tế từ mô hình thảy sang UI lúc khởi tạo
        TotalLength = _model.TotalLengthMm;
        ShapeType = _model.ShapeType;

        // Đặt mặc định chiều dài cắt bằng 1 nửa cây thép để tránh lỗi
        CutLength = Math.Round(TotalLength / 2, 0);
    }

    // Luồng gán tự động: Chuyển sang Đồng trục (2) hoặc Gap (3) thì Lap tự động = 0
    partial void OnSelectedModeChanged(int value)
    {
        if (value == 2 || value == 3) LapLength = 0;
        else if (value == 1 && LapLength == 0) LapLength = 1000; // Trả lại mặc định nếu về Sole
        ForceUpdatePreview();
    }

    partial void OnLapLengthChanged(double value) => ForceUpdatePreview();
    partial void OnGapLengthChanged(double value) => ForceUpdatePreview();
    partial void OnOffsetDirectionChanged(int value) => ForceUpdatePreview();
    partial void OnCutLengthChanged(double value) => ForceUpdatePreview();

    public void ForceUpdatePreview()
    {
        // Chặn lỗi người dùng nhập số âm hoặc vượt quá chiều dài tối đa
        if (CutLength <= 0 || CutLength >= TotalLength) return;

        _eventWrapper.Raise(() => _model.UpdatePreview(SelectedMode, LapLength, GapLength, OffsetDirection, CutLength));
    }

    [RelayCommand]
    private void PickRebar()
    {
        HideAction?.Invoke();
        _eventWrapper.Raise(() =>
        {
            bool hasPicked = _model.PickTarget();
            if (hasPicked)
            {
                TotalLength = _model.TotalLengthMm;
                ShapeType = _model.ShapeType;
                ShapeDirection = _model.ShapeDirection; // Thêm dòng này
                CutLength = Math.Round(TotalLength / 2, 0);
                ForceUpdatePreview();
            }
            ShowAction?.Invoke();
        });
    }
    [RelayCommand]
    private void Run()
    {
        IsConfirmed = true;   // 1. Khóa lệnh Cancel để tránh xung đột
        HideAction?.Invoke(); // 2. Tạm ẩn cửa sổ đi ngay lập tức cho mượt

        // 3. Gửi lệnh nhờ Revit xử lý
        _eventWrapper.Raise(() =>
        {
            // Revit tiến hành xóa thép gốc, xóa màu xanh đỏ biến thành thép thật
            _model.FinalizeSplit();

            // 4. SAU KHI REVIT CHẠY XONG XUÔI, mới chính thức khai tử cửa sổ WPF
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                CloseAction?.Invoke();
            });
        });
    }

    [RelayCommand]
    private void Cancel()
    {
        IsConfirmed = true;   // 1. Đánh dấu cờ để chặn vòng lặp
        HideAction?.Invoke(); // 2. Ẩn UI ngay lập tức cho mượt

        // 3. Nhờ Revit dọn dẹp rác (Xóa thép xanh đỏ)
        _eventWrapper.Raise(() =>
        {
            _model.CancelSplit();

            // 4. Dọn xong mới chính thức đóng cửa sổ
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                CloseAction?.Invoke();
            });
        });
    }
}