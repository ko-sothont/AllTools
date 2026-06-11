using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using BIMFilterSyncService.Models;
using BIMFilterSyncService.Services;

namespace BIMFilterSyncService.ViewModels
{
    public partial class BIMFilterSyncServiceViewModel : ObservableObject
    {
        private readonly IFilterSyncService _syncService;
        private Document _sourceDoc;
        private Document _targetDoc;
        public List<SyncMode> AvailableModes { get; } = new List<SyncMode> { SyncMode.SmartSync, SyncMode.ForceSync };
        public List<SyncAction> AvailableActions { get; } = Enum.GetValues(typeof(SyncAction)).Cast<SyncAction>().ToList();
        // Danh sách Filter hiển thị lên DataGrid
        [ObservableProperty]
        private ObservableCollection<FilterDiffResult> _diffResults = new ObservableCollection<FilterDiffResult>();

        // Dòng Filter đang được click chọn (Để hiện Text chi tiết sang bảng bên phải)
        [ObservableProperty]
        private FilterDiffResult _selectedDiffResult;

        // Chế độ Sync (SmartSync / ForceSync)
        [ObservableProperty]
        private SyncMode _currentMode = SyncMode.SmartSync;

        public BIMFilterSyncServiceViewModel(IFilterSyncService syncService)
        {
            _syncService = syncService;
            LoadData();
        }

        // ========================================================================
        // 1. LẤY DỮ LIỆU TỪ 2 FILE (Sử dụng Nice3point Toolkit)
        // ========================================================================
        private void LoadData()
        {
            // Lấy Document đích (File đang thao tác)
            _targetDoc = Nice3point.Revit.Toolkit.Context.ActiveDocument;
            var app = Nice3point.Revit.Toolkit.Context.Application;

            // Tìm file đang mở thứ 2 để làm file Nguồn (Template chuẩn)
            _sourceDoc = app.Documents.Cast<Document>()
                .FirstOrDefault(d => d.Title != _targetDoc.Title && !d.IsLinked);

            if (_sourceDoc == null)
            {
                TaskDialog.Show("Cảnh báo", "Vui lòng mở thêm 1 file Revit (File chuẩn) để quét Filter!");
                return;
            }

            // Quét và đưa vào danh sách hiển thị
            var diffs = _syncService.GetDiffs(_sourceDoc, _targetDoc);
            foreach (var diff in diffs) DiffResults.Add(diff);
            
            UpdateDefaultActions();
        }

        // ========================================================================
        // 2. LOGIC CHẾ ĐỘ SYNC (Chạy tự động khi đổi Mode trên UI)
        // ========================================================================
        partial void OnCurrentModeChanged(SyncMode value)
        {
            UpdateDefaultActions();
            
            // Mẹo nhỏ: Refresh UI DataGrid bằng cách gán lại Collection
            var temp = DiffResults.ToList();
            DiffResults.Clear();
            foreach (var item in temp) DiffResults.Add(item);
        }

        private void UpdateDefaultActions()
        {
            foreach (var diff in DiffResults)
            {
                if (diff.Status == DiffStatus.New)
                    diff.SelectedAction = SyncAction.Add;
                else if (diff.Status == DiffStatus.Same)
                    diff.SelectedAction = SyncAction.Skip;
                else if (diff.Status == DiffStatus.Different)
                    // NẾU FORCE (Bắt buộc) -> Overwrite. NẾU SMART (Cá nhân) -> Skip để tự chọn
                    diff.SelectedAction = CurrentMode == SyncMode.ForceSync ? SyncAction.Overwrite : SyncAction.Skip;
            }
        }

        // ========================================================================
        // 3. THỰC THI COMMANDS KHI BẤM NÚT
        // ========================================================================
        [RelayCommand]
        private void ApplySelected(Window window)
        {
            if (_sourceDoc == null || SelectedDiffResult == null) return;

            if (SelectedDiffResult.SelectedAction == SyncAction.Skip)
            {
                TaskDialog.Show("Thông báo", "Filter này đang được đặt là 'Skip' (Bỏ qua). Vui lòng chọn hành động khác (Add/Overwrite)!");
                return;
            }

            _syncService.ApplySync(_sourceDoc, _targetDoc, new[] { SelectedDiffResult });
            
            TaskDialog.Show("Thành công", $"Đã đồng bộ Filter: {SelectedDiffResult.Source.Name}");
            window?.Close(); // Đóng giao diện
        }

        [RelayCommand]
        private void ApplyAll(Window window)
        {
            if (_sourceDoc == null) return;

            // Lấy tất cả các Filter mà người dùng KHÔNG CỐ TÌNH ĐẶT LÀ "SKIP"
            var toApply = DiffResults.Where(x => x.SelectedAction != SyncAction.Skip).ToList();

            if (!toApply.Any())
            {
                TaskDialog.Show("Thông báo", "Không có Filter nào được chọn để đồng bộ!");
                return;
            }

            _syncService.ApplySync(_sourceDoc, _targetDoc, toApply);
            
            TaskDialog.Show("Thành công", $"Đã đồng bộ thành công {toApply.Count} Filters!");
            window?.Close(); // Đóng giao diện
        }
    }
}