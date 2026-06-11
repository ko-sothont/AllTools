using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BIMSheetResequencer.Models
{
    public class SheetItemModel : ObservableObject
    {
        public ElementId SheetId { get; set; }
        public string SheetName { get; set; }
        public string CurrentNumber { get; set; } // Số hiệu cũ

        // Phục vụ cơ chế phân tích (Parser) ngầm định
        public ParsedSheetNumber ParsedData { get; set; }

        private string _newNumber;
        public string NewNumber // Số hiệu mới (Sẽ tự động cập nhật khi người dùng chỉnh Config)
        {
            get => _newNumber;
            set => SetProperty(ref _newNumber, value);
        }

        private bool _isSelected = true;
        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }
    }
}