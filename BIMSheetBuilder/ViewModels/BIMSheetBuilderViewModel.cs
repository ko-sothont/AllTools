using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Linq;
using System.Windows;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using BIMSheetBuilder.Models;
using BIMSheetBuilder.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BIMSheetBuilder.ViewModels
{
    public partial class BIMSheetBuilderViewModel : ObservableObject
    {
        private readonly SheetBuilderService _service;
        private readonly Document _doc;

        // =========================================================================
        // 1. DỮ LIỆU ĐẨY LÊN GIAO DIỆN (Binding Properties)
        // =========================================================================

        // Chứa toàn bộ cấu hình người dùng nhập vào
        [ObservableProperty]
        private SheetCreationRule _rule = new SheetCreationRule();

        // Danh sách Sheet "ảo" hiện lên bảng DataGrid
        [ObservableProperty]
        private ObservableCollection<PlannedSheetModel> _previewSheets = new ObservableCollection<PlannedSheetModel>();

        // Danh sách các Khung tên (Title Blocks) cho ComboBox
        [ObservableProperty]
        private ObservableCollection<FamilySymbol> _titleBlocks;

        // Khung tên người dùng đang chọn
        [ObservableProperty]
        private FamilySymbol _selectedTitleBlock;
        // 1. Thêm thuộc tính IsSelectAll (Mặc định tick chọn sẵn)
        // Biến lưu trữ giá trị thực (Backing field)
        private bool _isSelectAll = true;

        // Thuộc tính Public để Binding ra giao diện
        public bool IsSelectAll
        {
            get => _isSelectAll;
            set
            {
                // Nếu giá trị có sự thay đổi
                if (_isSelectAll != value)
                {
                    _isSelectAll = value;

                    // 1. Báo cho UI biết là nút check trên Header đã đổi trạng thái
                    // (Nếu ViewModel của bạn dùng hàm khác như RaisePropertyChanged thì hãy đổi tên lại cho đúng nhé)
                    OnPropertyChanged(nameof(IsSelectAll));

                    // 2. Chạy vòng lặp tick/bỏ tick toàn bộ danh sách
                    if (PreviewSheets != null)
                    {
                        foreach (var sheet in PreviewSheets)
                        {
                            sheet.IsSelected = value;
                        }
                    }
                }
            }
        }
        // Các danh sách Enum tĩnh cho ComboBox chọn quy tắc
        public List<GroupByRule> GroupByOptions { get; } = Enum.GetValues(typeof(GroupByRule)).Cast<GroupByRule>().ToList();
        public List<PlacementLayout> LayoutOptions { get; } = Enum.GetValues(typeof(PlacementLayout)).Cast<PlacementLayout>().ToList();

        // Danh sách các View (Mặt bằng) rảnh rỗi chưa bị gán vào Sheet nào
        public List<View> CandidateViews { get; set; } = new List<View>();

        // =========================================================================
        // 2. KHỞI TẠO (Constructor)
        // =========================================================================
        public BIMSheetBuilderViewModel(SheetBuilderService service)
        {
            _service = service;
            // Dùng Toolkit để lấy Document hiện tại cực nhanh không cần truyền tham số
            _doc = Nice3point.Revit.Toolkit.Context.ActiveDocument;

            LoadData();
        }

        private void LoadData()
        {
            // 1. Quét tìm tất cả TitleBlock trong file
            var tbs = new FilteredElementCollector(_doc)
                .OfCategory(BuiltInCategory.OST_TitleBlocks)
                .OfClass(typeof(FamilySymbol))
                .Cast<FamilySymbol>()
                .ToList();

            TitleBlocks = new ObservableCollection<FamilySymbol>(tbs);
            SelectedTitleBlock = tbs.FirstOrDefault();

            // 2. Lấy danh sách ID của TẤT CẢ các View ĐÃ NẰM TRÊN SHEET
            var placedViewIds = new FilteredElementCollector(_doc)
                .OfClass(typeof(Viewport))
                .Cast<Viewport>()
                .Select(vp => vp.ViewId)
                .ToHashSet();

            // 3. Lọc ra các Floor Plan hợp lệ (Chưa bị gán lên Sheet)
            CandidateViews = new FilteredElementCollector(_doc)
                .OfClass(typeof(ViewPlan))
                .Cast<ViewPlan>()
                .Where(v => !v.IsTemplate &&
                            (v.ViewType == ViewType.FloorPlan || v.ViewType == ViewType.EngineeringPlan) &&
                            !placedViewIds.Contains(v.Id)) // Thuật toán loại trừ những view đã bị gán
                .Cast<View>()
                .ToList();
        }

        // =========================================================================
        // 3. CÁC NÚT BẤM (Commands)
        // =========================================================================

        // Hàm chạy khi người dùng bấm nút "Generate Preview"
        [RelayCommand]
        private void GeneratePreview()
        {
            if (!CandidateViews.Any())
            {
                TaskDialog.Show("Thông báo", "Không tìm thấy mặt bằng (Floor Plan) nào hợp lệ để gán lên bản vẽ. (Các view có thể đã nằm trên Sheet khác).");
                return;
            }

            // Gọi anh "Đầu bếp" Service xử lý thuật toán chia nhóm
            var plans = _service.GeneratePreview(CandidateViews, Rule);

            // Xóa dữ liệu cũ và đổ dữ liệu mới lên DataGrid
            PreviewSheets.Clear();
            foreach (var plan in plans)
            {
                PreviewSheets.Add(plan);
            }
        }

        // Hàm chạy khi người dùng bấm nút "Create All"
        [RelayCommand]
        private void CreateSheets(Window window)
        {
            if (SelectedTitleBlock == null)
            {
                TaskDialog.Show("Lỗi", "Vui lòng chọn một Khung tên (Title Block) trước khi tạo!");
                return;
            }

            if (!PreviewSheets.Any(p => p.IsSelected))
            {
                TaskDialog.Show("Thông báo", "Vui lòng bấm 'Preview' và tick chọn ít nhất 1 Sheet để tạo!");
                return;
            }

            // Truyền dữ liệu xuống Service để bật Transaction tạo Sheet thật
            int count = _service.CreateSheets(_doc, PreviewSheets.ToList(), SelectedTitleBlock.Id, Rule);

            TaskDialog.Show("Thành công", $"Đã khởi tạo thành công {count} bản vẽ!");

            // Đóng cửa sổ sau khi xong
            window?.Close();
        }
    }
}