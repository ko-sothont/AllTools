using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BIMSheetBuilder.Models
{
    public partial class PlannedSheetModel : ObservableObject
    {
        // Ô Checkbox cho phép người dùng tick chọn (Tạo hoặc Bỏ qua sheet này)
        [ObservableProperty]
        private bool _isSelected = true;

        // Số hiệu bản vẽ (Cho phép sửa tay trên bảng)
        [ObservableProperty]
        private string _sheetNumber;

        // Tên bản vẽ (Cho phép sửa tay trên bảng)
        [ObservableProperty]
        private string _sheetName;

        // Danh sách các View (Mặt bằng/Mặt cắt) sẽ được thả vào tờ Sheet này
        public List<View> SourceViews { get; set; } = new List<View>();

        // Thuộc tính hiển thị số lượng View lên bảng
        public int ViewCount => SourceViews.Count;
    }
}