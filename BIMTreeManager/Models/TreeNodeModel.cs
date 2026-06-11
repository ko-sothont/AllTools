using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Xml.Linq;
using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BIMTreeManager.Models
{
    /// <summary>
    /// Model đại diện cho 1 cấp trên Cây phân cấp (BIM Tree)
    /// Kế thừa ObservableObject để hỗ trợ WPF DataBinding (Mở/Đóng, Chọn node)
    /// </summary>
    public partial class TreeNodeModel : ObservableObject
    {
        [ObservableProperty]
        private string _name;

        [ObservableProperty]
        private bool _isExpanded;

        [ObservableProperty]
        private bool _isSelected;

        // Cấp bậc của Node trên cây (0 = Root, 1 = Category, 2 = Type...)
        public int Level { get; set; }

        // Đường dẫn đầy đủ để truy vết (Vd: Root\Doors\M_Single-Flush)
        public string Path { get; set; }

        // Tên của Parameter được dùng để gom nhóm tạo ra Node này
        public string ParameterName { get; set; }

        // Danh sách ID của các đối tượng thuộc Node này (và cả các Node con của nó)
        public List<ElementId> ElementIds { get; set; } = new List<ElementId>();

        // Danh sách các Node con (Dùng ObservableCollection để UI tự cập nhật nếu thêm/bớt)
        public ObservableCollection<TreeNodeModel> Children { get; set; } = new ObservableCollection<TreeNodeModel>();

        // Số lượng Element thực tế thuộc Node này (FR-2)
        public int Count => ElementIds.Count;

        // Tên hiển thị trên UI có kèm theo Count (Ví dụ: "M_Single-Flush (12)")
        public string DisplayName => $"{Name} ({Count})";

        public TreeNodeModel()
        {
            // Mặc định Tree Node bị đóng (NFR-3: Hỗ trợ Lazy Load sau này)
            IsExpanded = false;
        }
    }
}