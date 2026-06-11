using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using BIMSheetResequencer.Models;
using BIMSheetResequencer.Services;
using Nice3point.Revit.Toolkit;

namespace BIMSheetResequencer.ViewModels
{
    // Bỏ chữ 'partial' đi vì không dùng sinh code tự động nữa
    public class BIMSheetResequencerViewModel : ObservableObject
    {
        private readonly ResequenceService _service;
        private readonly SheetNumberParser _parser;
        private readonly Document _doc;

        // ===============================================
        // 1. CHUYỂN ĐỔI SANG FULL PROPERTY TRUYỀN THỐNG
        // ===============================================

        private ResequenceOptions _options;
        public ResequenceOptions Options
        {
            get => _options;
            set => SetProperty(ref _options, value);
        }

        private ObservableCollection<SheetItemModel> _previewSheets;
        public ObservableCollection<SheetItemModel> PreviewSheets
        {
            get => _previewSheets;
            set => SetProperty(ref _previewSheets, value);
        }

        private bool _isSelectAll = true;
        public bool IsSelectAll
        {
            get => _isSelectAll;
            set
            {
                if (SetProperty(ref _isSelectAll, value))
                {
                    if (PreviewSheets != null)
                    {
                        foreach (var sheet in PreviewSheets) sheet.IsSelected = value;
                    }
                }
            }
        }

        // 2. KHAI BÁO COMMAND THỦ CÔNG
        public ICommand ExecuteCommand { get; }

        // ===============================================
        // 3. KHỞI TẠO VÀ XỬ LÝ LOGIC
        // ===============================================

        public BIMSheetResequencerViewModel(ResequenceOptions options, ResequenceService service, SheetNumberParser parser)
        {
            Options = options;
            _service = service;
            _parser = parser;
            _doc = Context.ActiveDocument;

            // Gán hàm Execute vào Command
            ExecuteCommand = new RelayCommand<Window>(Execute);

            LoadData();

            // Đăng ký sự kiện: Cứ mỗi khi người dùng đổi Option trên UI, tự động chạy lại Preview
            if (Options != null)
            {
                Options.PropertyChanged += (s, e) => RefreshPreview();
            }
        }

        private void LoadData()
        {
            if (_doc == null) return;

            var sheets = new FilteredElementCollector(_doc)
                .OfCategory(BuiltInCategory.OST_Sheets)
                .WhereElementIsNotElementType()
                .Cast<ViewSheet>()
                .Select(s =>
                {
                    // 1. Tên mặc định cho các bản vẽ bình thường (Không thuộc Assembly)
                    string displaySheetName = $"{s.SheetNumber} - {s.Name}";

                    // 2. TÌM LẠI ĐÚNG THUỘC TÍNH CỦA ASSEMBLY SHEET
                    if (s.AssociatedAssemblyInstanceId != ElementId.InvalidElementId)
                    {
                        var assembly = _doc.GetElement(s.AssociatedAssemblyInstanceId);
                        if (assembly != null)
                        {
                            // Nếu là Assembly Sheet -> Hiển thị đúng như bạn muốn: "Sheet - 1FL..."
                            displaySheetName = $"{s.Name} - {assembly.Name}";
                        }
                    }

                    // 3. Trả về Model hiển thị
                    return new SheetItemModel
                    {
                        SheetId = s.Id,
                        SheetName = displaySheetName,
                        CurrentNumber = s.SheetNumber,
                        ParsedData = _parser.Parse(s.SheetNumber),
                        IsSelected = true
                    };
                })
                .OrderBy(s => s.ParsedData.Prefix)
                .ThenBy(s => s.ParsedData.Number)
                .ToList();

            PreviewSheets = new ObservableCollection<SheetItemModel>(sheets);
            RefreshPreview();
        }

        private void RefreshPreview()
        {
            if (PreviewSheets == null || !PreviewSheets.Any()) return;

            // Xóa sạch cột "Số mới" cũ đi
            foreach (var item in PreviewSheets) item.NewNumber = "";

            // CHỈ LỌC NHỮNG BẢN VẼ CÓ SỐ VÀ "ĐƯỢC TICK CHỌN" ĐỂ TÍNH TOÁN DỰ KIẾN
            var validSheets = PreviewSheets
                .Where(x => x.ParsedData.Number.HasValue && x.IsSelected)
                .ToList();

            // ... (Phần code GroupBy và vòng lặp ở dưới giữ nguyên)
            var groups = Options.PreservePrefix
                ? validSheets.GroupBy(x => x.ParsedData.Prefix + x.ParsedData.Suffix).ToList()
                : new System.Collections.Generic.List<System.Linq.IGrouping<string, SheetItemModel>> { validSheets.GroupBy(x => "All").First() };

            foreach (var group in groups)
            {
                int currentNum = Options.StartNumber;
                var sorted = group.OrderBy(x => x.ParsedData.Number).ToList();

                foreach (var item in sorted)
                {
                    item.NewNumber = item.ParsedData.Format(currentNum);
                    currentNum += Options.Step;
                }
            }
        }

        // Bỏ thẻ [RelayCommand] đi
        private void Execute(Window window)
        {
            var selectedSheets = PreviewSheets.Where(x => x.IsSelected).Select(x => x.SheetId).ToList();

            if (!selectedSheets.Any())
            {
                TaskDialog.Show("Cảnh báo", "Vui lòng chọn ít nhất 1 bản vẽ để đánh số.");
                return;
            }

            // BỌC TRY...CATCH Ở ĐÂY ĐỂ BẮT LỖI TỪ SERVICES NÉM LÊN
            try
            {
                var results = _service.Execute(_doc, selectedSheets, Options);
                TaskDialog.Show("Thành công", $"Đã đánh lại số hiệu thành công cho {results.Count} bản vẽ!");
                window?.Close();
            }
            catch (System.Exception ex)
            {
                // Bắt lỗi trùng tên và hiển thị cảnh báo sang trọng cho người dùng
                TaskDialog.Show("Cảnh báo Trùng lặp", ex.Message);
            }
        }
        public bool IsAutoSyncEnabled
        {
            get => EventMonitorService.IsAutoSyncEnabled;
            set
            {
                if (EventMonitorService.IsAutoSyncEnabled != value)
                {
                    if (value)
                    {
                        EventMonitorService.Start(_doc.Application);
                    }
                    else
                    {
                        EventMonitorService.Stop(_doc.Application);
                    }
                    OnPropertyChanged(nameof(IsAutoSyncEnabled));
                }
            }
        }
    }
}