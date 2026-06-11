using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using PrintSheet.Models;

namespace PrintSheet.Utils
{
    public class RevitExportService
    {
        private readonly Document _doc;

        public RevitExportService(Document doc)
        {
            _doc = doc;
        }

        // ==========================================
        // 1. LẤY DANH SÁCH BẢN VẼ
        // ==========================================
        public List<PrintableSheet> GetPrintableSheets()
        {
            var sheets = new FilteredElementCollector(_doc)
                .OfClass(typeof(ViewSheet))
                .Cast<ViewSheet>()
                .Where(s => !s.IsPlaceholder)
                .ToList();

            var result = new List<PrintableSheet>();

            foreach (var sheet in sheets)
            {
                result.Add(new PrintableSheet
                {
                    SheetId = sheet.Id,
                    IsSelected = true,
                    SheetNumber = sheet.SheetNumber,
                    SheetName = sheet.Name,
                    PaperSize = GetPaperSizeFromSheet(sheet)
                });
            }
            return result;
        }

        private string GetPaperSizeFromSheet(ViewSheet sheet)
        {
            var titleBlock = new FilteredElementCollector(_doc, sheet.Id)
                .OfCategory(BuiltInCategory.OST_TitleBlocks)
                .OfClass(typeof(FamilyInstance))
                .Cast<FamilyInstance>()
                .FirstOrDefault();

            if (titleBlock == null) return "Unknown";

            Parameter pWidth = titleBlock.get_Parameter(BuiltInParameter.SHEET_WIDTH);
            Parameter pHeight = titleBlock.get_Parameter(BuiltInParameter.SHEET_HEIGHT);

            if (pWidth != null && pHeight != null)
            {
                double widthMm = UnitUtils.ConvertFromInternalUnits(pWidth.AsDouble(), UnitTypeId.Millimeters);
                double heightMm = UnitUtils.ConvertFromInternalUnits(pHeight.AsDouble(), UnitTypeId.Millimeters);

                double maxDim = System.Math.Max(widthMm, heightMm);

                if (maxDim > 1180 && maxDim < 1200) return "A0";
                if (maxDim > 835 && maxDim < 850) return "A1";
                if (maxDim > 585 && maxDim < 600) return "A2";
                if (maxDim > 410 && maxDim < 430) return "A3";
                if (maxDim > 285 && maxDim < 305) return "A4";
            }
            return "Custom";
        }

        // ==========================================
        // 2A. XUẤT PDF GỘP (COMBINED)
        // ==========================================
        public void ExportCombinedPdf(List<ElementId> sheetIds, string exportFolder, string combinedFileName, PrintOptions options)
        {
            PDFExportOptions pdfOptions = GetPdfOptions(options);
            pdfOptions.Combine = true;
            pdfOptions.FileName = combinedFileName;

            _doc.Export(exportFolder, sheetIds, pdfOptions);
        }

        // ==========================================
        // 2B. XUẤT PDF ĐƠN LẺ TÁCH RỜI (SINGLE)
        // ==========================================
        public void ExportSinglePdf(ElementId sheetId, string exportFolder, string customFileName, PrintOptions options)
        {
            PDFExportOptions pdfOptions = GetPdfOptions(options);
            pdfOptions.Combine = true;
            pdfOptions.FileName = customFileName;

            _doc.Export(exportFolder, new List<ElementId> { sheetId }, pdfOptions);
        }

        // ==========================================
        // 3. XUẤT DWG ĐƠN LẺ
        // ==========================================
        public void ExportSingleDwg(ElementId sheetId, string exportFolder, string customFileName, DWGExportOptions dwgOptions)
        {
            _doc.Export(exportFolder, customFileName, new List<ElementId> { sheetId }, dwgOptions);
        }
        // ==========================================
        // HÀM HỖ TRỢ CHUYỂN ĐỔI KIỂU DỮ LIỆU
        // ==========================================
        private PDFExportOptions GetPdfOptions(PrintOptions options)
        {
            var pdfOptions = new PDFExportOptions
            {
                PaperFormat = ExportPaperFormat.Default,
                PaperPlacement = options.IsCenterPlacement ? PaperPlacementType.Center : PaperPlacementType.Margins,
                ZoomType = options.IsFitToPage ? ZoomType.FitToPage : ZoomType.Zoom,
                ZoomPercentage = options.ZoomPercentage,

                // TÊN CHUẨN CỦA REVIT API ĐỂ KHÔNG BỊ LỖI
                HideReferencePlane = options.HideRefPlanes,
                HideScopeBoxes = options.HideScopeBoxes,
                HideCropBoundaries = options.HideCropBoundaries,
                HideUnreferencedViewTags = options.HideUnreferencedTags,
                MaskCoincidentLines = options.MaskCoincidentLines,
                ReplaceHalftoneWithThinLines = options.ReplaceHalftoneWithThinLines,

                RasterQuality = GetRasterQuality(options.RasterQuality),
                ColorDepth = GetColorDepth(options.Colors)
            };

            if (!options.IsCenterPlacement)
            {
                pdfOptions.OriginOffsetX = UnitUtils.ConvertToInternalUnits(options.OffsetX, UnitTypeId.Millimeters);
                pdfOptions.OriginOffsetY = UnitUtils.ConvertToInternalUnits(options.OffsetY, UnitTypeId.Millimeters);
            }

            return pdfOptions;
        }

        private RasterQualityType GetRasterQuality(string quality)
        {
            switch (quality)
            {
                case "Low": return RasterQualityType.Low;
                case "Medium": return RasterQualityType.Medium;
                case "Presentation": return RasterQualityType.Presentation;
                default: return RasterQualityType.High;
            }
        }

        private ColorDepthType GetColorDepth(string color)
        {
            switch (color)
            {
                case "Color": return ColorDepthType.Color;
                case "Black Lines": return ColorDepthType.BlackLine;
                default: return ColorDepthType.GrayScale;
            }
        }
        // 1. Hàm lấy danh sách tên các Setup đổ vào ComboBox
        public List<string> GetDwgExportSetupNames()
        {
            var setups = new FilteredElementCollector(_doc)
                .OfClass(typeof(ExportDWGSettings))
                .Cast<ExportDWGSettings>()
                .Select(x => x.Name)
                .ToList();

            setups.Insert(0, "<in-session export setup>");
            return setups;
        }

        // 2. Hàm chuyển tên Setup thành thông số cấu hình DWG thực tế
        public DWGExportOptions GetDwgOptionsByName(string setupName)
        {
            if (setupName == "<in-session export setup>" || string.IsNullOrEmpty(setupName))
                return new DWGExportOptions();

            var setup = new FilteredElementCollector(_doc)
                .OfClass(typeof(ExportDWGSettings))
                .Cast<ExportDWGSettings>()
                .FirstOrDefault(x => x.Name == setupName);

            return setup != null ? setup.GetDWGExportOptions() : new DWGExportOptions();
        }
    }
}