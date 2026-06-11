using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Autodesk.Revit.DB;
namespace PrintSheet.Models
{
    public partial class PrintableSheet : ObservableObject
    {
        public ElementId SheetId { get; set; }

        [ObservableProperty]
        private bool _isSelected;

        public string SheetNumber { get; set; }
        public string SheetName { get; set; }
  

        // 1. Định dạng
        public bool ExportPdf { get; set; }
        public bool ExportDwg { get; set; }

        // 2. Máy in & Giấy
        public string PrinterName { get; set; }
   
        public bool IsLandscape { get; set; }

        // 3. Vị trí & Zoom
        public bool IsCenterPlacement { get; set; }
        public double OffsetX { get; set; }
        public double OffsetY { get; set; }
        public bool IsFitToPage { get; set; }
        public int ZoomPercentage { get; set; }

        // 4. Đồ họa
        public bool IsVectorProcessing { get; set; }
        public string RasterQuality { get; set; }
        public string Colors { get; set; }

        // 5. Options ẩn/hiện
        public bool HideRefPlanes { get; set; }
        public bool HideScopeBoxes { get; set; }
        public bool HideCropBoundaries { get; set; }

        // 6. Quy tắc tệp
        public bool IsCombinePdf { get; set; }
        public string ExportPath { get; set; }

        public string PaperSize { get; set; }
    }
}
