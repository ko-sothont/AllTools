using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BIMLegendCopier.Models
{
    public partial class SheetItemModel : ObservableObject
    {
        // Thuộc tính quan sát được để UI tự động cập nhật khi người dùng tick chọn
        [ObservableProperty]
        private bool _isSelected = false;

        public string SheetNumber { get; set; }
        public string SheetName { get; set; }
        public ElementId SheetId { get; set; }
    }
}
