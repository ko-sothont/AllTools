using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Net.NetworkInformation;
using System.Windows.Data;
using System.Windows.Forms;
using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PrintSheet.Models;
using PrintSheet.Utils;

namespace PrintSheet.ViewModels
{
    public partial class ExportViewModel : ObservableObject
    {
        private readonly RevitExportService _exportService;

        [ObservableProperty]
        private ObservableCollection<PrintableSheet> _sheets;

        [ObservableProperty]
        private bool _isCombinePdf = false;
        [ObservableProperty] private bool _isDwg = false;
        [ObservableProperty] private bool _isDgn = false;
        [ObservableProperty] private bool _isDwf = false;
        [ObservableProperty] private bool _isNwc = false;
        [ObservableProperty] private bool _isIfc = false;
        [ObservableProperty] private bool _isImg = false;
        [ObservableProperty] private bool _isPdf = true;

        partial void OnIsPdfChanged(bool value)
        {
            // Nếu người dùng tích chọn PDF -> Ép DWG phải bỏ chọn
            if (value == true)
            {
                IsDwg = false;
            }
        }

        partial void OnIsDwgChanged(bool value)
        {
            // Nếu người dùng tích chọn DWG -> Ép PDF phải bỏ chọn
            if (value == true)
            {
                IsPdf = false;
            }
        }

        [ObservableProperty] private bool _viewLinksInBlue = false;
        [ObservableProperty] private bool _hideRefPlanes = true;
        [ObservableProperty] private bool _hideUnreferencedTags = false;
        [ObservableProperty] private bool _maskCoincidentLines = false;
        [ObservableProperty] private bool _hideScopeBoxes = true;
        [ObservableProperty] private bool _hideCropBoundaries = true;
        [ObservableProperty] private bool _replaceHalftoneWithThinLines = false;
        [ObservableProperty] private string _exportPath = @"C:\Export";
        [ObservableProperty] private string _searchTerm = string.Empty;
        [ObservableProperty] private int _selectedSheetsCount;

        [ObservableProperty] private int _totalSheetsCount;

        [ObservableProperty] private ObservableCollection<string> _dwgSetups;
        [ObservableProperty] private string _selectedDwgSetup;

        [ObservableProperty]
        private int _progressValue = 0; // Giá trị thanh chạy (0 - 100)

        [ObservableProperty]
        private string _progressPercentage = "0%"; // Chữ số hiển thị to bên phải

        [ObservableProperty]
        private string _progressStatus = "Đã sẵn sàng"; // Chữ nhỏ hiển thị trạng thái

        [ObservableProperty]
        private string _printerName = "PDF24 (Mặc định)";

        [ObservableProperty]
        private string _paperSize = "A3";

        [ObservableProperty]
        private double _offsetX = 0.0; // Tọa độ Offset X

        [ObservableProperty]
        private double _offsetY = 0.0; // Tọa độ Offset Y

        [ObservableProperty]
        private int _zoomPercentage = 100; // Độ phóng (%)

        [ObservableProperty]
        private string _namingRule = "<SheetNumber> - <SheetName>";

        // --- HƯỚNG GIẤY (ORIENTATION) ---
        [ObservableProperty] private bool _isPortrait = false;
        [ObservableProperty] private bool _isLandscape = true; // Mặc định chọn ngang

        // --- XỬ LÝ ẨN NÉT (HIDDEN LINE VIEWS) ---
        [ObservableProperty] private bool _isVectorProcessing = true; // Mặc định chọn Vector
        [ObservableProperty] private bool _isRasterProcessing = false;

        // --- VỊ TRÍ CĂN LỀ (PAPER PLACEMENT) ---
        [ObservableProperty] private bool _isCenterPlacement = false;
        [ObservableProperty] private bool _isOffsetPlacement = true; // Mặc định Offset

        // --- ĐỘ PHÓNG (ZOOM) ---
        [ObservableProperty] private bool _isFitToPage = false;
        [ObservableProperty] private bool _isZoomSize = true; // Mặc định Zoom 100%

        // Xử lý đồ họa (Appearance)
        [ObservableProperty]
        private string _rasterQuality = "High";

        [ObservableProperty]
        private string _colors = "Grayscale";
        public ExportViewModel(RevitExportService exportService)
        {
            _exportService = exportService;
            LoadSheets();
        }

        private void LoadSheets()
        {
            // Lấy dữ liệu từ Revit
            var sheetData = _exportService.GetPrintableSheets();
            Sheets = new ObservableCollection<PrintableSheet>(sheetData);

            // Khởi tạo tổng số lượng
            TotalSheetsCount = Sheets.Count;

            // Đăng ký sự kiện: Bất cứ khi nào 1 bản vẽ bị check/uncheck -> Cập nhật lại số lượng
            foreach (var sheet in Sheets)
            {
                sheet.PropertyChanged += Sheet_PropertyChanged;
            }
            UpdateSelectedCount();

            // Cấu hình bộ lọc (Search) cho DataGrid
            var view = CollectionViewSource.GetDefaultView(Sheets);
            view.Filter = FilterSheet;

            DwgSetups = new ObservableCollection<string>(_exportService.GetDwgExportSetupNames());
            SelectedDwgSetup = DwgSetups.FirstOrDefault();
        }

        // Cập nhật số lượng bản vẽ đang được check
        private void Sheet_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(PrintableSheet.IsSelected))
            {
                UpdateSelectedCount();
            }
        }

        private void UpdateSelectedCount()
        {
            SelectedSheetsCount = Sheets.Count(s => s.IsSelected);

            // Yêu cầu giao diện kiểm tra lại xem có cần tick/bỏ tick ô "Chọn tất cả" trên Header không
            OnPropertyChanged(nameof(IsAllSelected));
        }

        // ==========================================
        // LOGIC TÌM KIẾM (SEARCH)
        // ==========================================

        private bool FilterSheet(object item)
        {
            if (item is PrintableSheet sheet)
            {
                if (string.IsNullOrWhiteSpace(SearchTerm))
                    return true;

                bool matchName = sheet.SheetName != null && sheet.SheetName.IndexOf(SearchTerm, StringComparison.OrdinalIgnoreCase) >= 0;
                bool matchNumber = sheet.SheetNumber != null && sheet.SheetNumber.IndexOf(SearchTerm, StringComparison.OrdinalIgnoreCase) >= 0;

                return matchName || matchNumber;
            }
            return false;
        }

        // Tự động gọi khi người dùng gõ vào ô TextBox Search
        partial void OnSearchTermChanged(string value)
        {
            CollectionViewSource.GetDefaultView(Sheets)?.Refresh();
        }

        // ==========================================
        // CÁC COMMAND (NÚT BẤM)
        // ==========================================

        [RelayCommand]
        private void SelectAll()
        {
            if (Sheets == null) return;

            // Chỉ "Chọn tất cả" những bản vẽ đang hiển thị (sau khi Search)
            var view = CollectionViewSource.GetDefaultView(Sheets);
            foreach (PrintableSheet sheet in view)
            {
                sheet.IsSelected = true;
            }
        }

        [RelayCommand]
        private void DeselectAll()
        {
            if (Sheets == null) return;

            // Chỉ "Bỏ chọn" những bản vẽ đang hiển thị
            var view = CollectionViewSource.GetDefaultView(Sheets);
            foreach (PrintableSheet sheet in view)
            {
                sheet.IsSelected = false;
            }
        }

        [RelayCommand]
        private void BrowseFolder()
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Select a folder to save exported PDFs";
                dialog.ShowNewFolderButton = true;

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    ExportPath = dialog.SelectedPath;
                }
            }
        }

        [RelayCommand]
        private async Task ExportAsync()
        {
            // 1. Lấy danh sách bản vẽ đã tích chọn
            var selectedSheets = Sheets.Where(s => s.IsSelected).ToList();
            if (selectedSheets.Count == 0)
            {
                System.Windows.Forms.MessageBox.Show("Vui lòng chọn ít nhất 1 bản vẽ để xuất!", "Thông báo", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Warning);
                return;
            }

            // 2. Kiểm tra định dạng
            if (!IsPdf && !IsDwg)
            {
                System.Windows.Forms.MessageBox.Show("Vui lòng chọn ít nhất 1 định dạng (PDF hoặc DWG)!", "Cảnh báo", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Warning);
                return;
            }

            // 3. Gom cấu hình
            var options = new PrintOptions
            {
                ExportPdf = this.IsPdf,
                ExportDwg = this.IsDwg,
                IsLandscape = this.IsLandscape,
                IsCenterPlacement = this.IsCenterPlacement,
                OffsetX = this.OffsetX,
                OffsetY = this.OffsetY,
                IsFitToPage = this.IsFitToPage,
                ZoomPercentage = this.ZoomPercentage,
                IsVectorProcessing = this.IsVectorProcessing,
                RasterQuality = this.RasterQuality,
                Colors = this.Colors,
                HideRefPlanes = this.HideRefPlanes,
                HideScopeBoxes = this.HideScopeBoxes,
                HideCropBoundaries = this.HideCropBoundaries,
                IsCombinePdf = this.IsCombinePdf,
                ExportPath = this.ExportPath
            };

            int total = selectedSheets.Count;
            ProgressValue = 0;
            ProgressPercentage = "0%";

            // =============================================================
            // 4. THỰC THI QUÁ TRÌNH XUẤT
            // =============================================================
            try
            {
                // KHAI BÁO BIẾN Ở ĐÂY ĐỂ DÙNG XUYÊN SUỐT TRONG KHỐI TRY
                List<string> tempDwgFiles = new List<string>();
                string tempDwgFolder = System.IO.Path.Combine(ExportPath, "Temp_DWG_Export");
                bool isCombineDwg = options.ExportDwg && options.IsCombinePdf;

                if (isCombineDwg && !System.IO.Directory.Exists(tempDwgFolder))
                {
                    System.IO.Directory.CreateDirectory(tempDwgFolder);
                }

                // --- GIAI ĐOẠN 1: XUẤT PDF GỘP ---
                if (options.ExportPdf && options.IsCombinePdf)
                {
                    ProgressStatus = $"Đang xuất gộp {total} bản vẽ thành 1 file PDF...";
                    var selectedSheetIds = selectedSheets.Select(s => s.SheetId).ToList();

                    string combinedName = NamingRule;
                    if (string.IsNullOrWhiteSpace(combinedName) || combinedName.Contains("<SheetNumber>") || combinedName.Contains("<SheetName>"))
                        combinedName = "Combined_Architectural_Set";
                    else
                        foreach (char c in System.IO.Path.GetInvalidFileNameChars()) { combinedName = combinedName.Replace(c.ToString(), "_"); }

                    _exportService.ExportCombinedPdf(selectedSheetIds, ExportPath, combinedName, options);
                    await Task.Yield();
                }

                // --- GIAI ĐOẠN 2: XUẤT RỜI ---
                if (options.ExportDwg || (options.ExportPdf && !options.IsCombinePdf))
                {
                    for (int i = 0; i < total; i++)
                    {
                        var sheet = selectedSheets[i];

                        string customName = NamingRule;
                        if (string.IsNullOrWhiteSpace(customName)) customName = sheet.SheetNumber;
                        customName = customName.Replace("<SheetNumber>", sheet.SheetNumber ?? "").Replace("<SheetName>", sheet.SheetName ?? "");
                        foreach (char c in System.IO.Path.GetInvalidFileNameChars()) customName = customName.Replace(c.ToString(), "_");

                        ProgressStatus = $"Đang xuất: {customName} ({i + 1}/{total})";
                        await Task.Yield();

                        if (options.ExportPdf && !options.IsCombinePdf)
                        {
                            _exportService.ExportSinglePdf(sheet.SheetId, ExportPath, customName, options);
                        }

                        if (options.ExportDwg)
                        {
                            string actualDwgExportPath = isCombineDwg ? tempDwgFolder : ExportPath;
                            // Lấy setup từ ComboBox
                            DWGExportOptions dwgOpt = _exportService.GetDwgOptionsByName(SelectedDwgSetup);
                            dwgOpt.MergedViews = isCombineDwg; // Áp dụng luật gộp Xref

                            // Xuất DWG
                            _exportService.ExportSingleDwg(sheet.SheetId, actualDwgExportPath, customName, dwgOpt);

                            if (isCombineDwg)
                            {
                                tempDwgFiles.Add(System.IO.Path.Combine(actualDwgExportPath, customName + ".dwg"));
                            }
                        }

                        int percent = (int)(((double)(i + 1) / total) * 100);
                        ProgressValue = percent;
                        ProgressPercentage = $"{percent}%";
                    }
                }

                // --- GIAI ĐOẠN 3: GỘP DWG ---
                if (isCombineDwg && tempDwgFiles.Count > 0)
                {
                    ProgressStatus = "Đang mở AutoCAD để gộp DWG...";
                    await Task.Yield();

                    await Task.Run(() =>
                    {
                        string finalDwgPath = System.IO.Path.Combine(ExportPath, "Combined_Drawing_Set.dwg");
                        PrintSheet.Utils.DWGMerger.MergeFiles(tempDwgFiles, finalDwgPath);
                    });

                    ProgressStatus = "Đang dọn dẹp...";
                    await Task.Yield();
                    try { System.IO.Directory.Delete(tempDwgFolder, true); } catch { }
                }

                ProgressValue = 100;
                ProgressPercentage = "100%";
                ProgressStatus = "Hoàn tất!";
                System.Windows.Forms.MessageBox.Show("Đã xuất xong toàn bộ bản vẽ!", "Thành công", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                ProgressStatus = "Gặp lỗi!";
                System.Windows.Forms.MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Error);
            }
        }

        public bool IsAllSelected
        {
            get
            {
                if (Sheets == null || !Sheets.Any()) return false;

                // Kiểm tra xem tất cả các bản vẽ ĐANG HIỂN THỊ (sau khi filter) có được check hết chưa
                var view = CollectionViewSource.GetDefaultView(Sheets);
                foreach (PrintableSheet sheet in view)
                {
                    if (!sheet.IsSelected) return false;
                }
                return true;
            }
            set
            {
                // Khi người dùng click vào CheckBox trên Header
                if (value)
                    SelectAll();
                else
                    DeselectAll();

                OnPropertyChanged(nameof(IsAllSelected));
            }
        }

        
    }
}