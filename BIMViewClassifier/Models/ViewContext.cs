namespace BIMViewClassifier.Models
{
    /// <summary>
    /// Root context chứa thông tin của View hiện tại, dùng để phân giải chuỗi Naming Pattern.
    /// </summary>
    public class ViewContext
    {
        public ViewProperties View { get; set; } = new ViewProperties();
    }

    /// <summary>
    /// Chứa các thuộc tính của Revit View đã được trích xuất sẵn.
    /// Map với cú pháp {view.xxx} trong Pattern.
    /// </summary>
    public class ViewProperties
    {
        public string Name { get; set; }
        public string Type { get; set; }
        public string Discipline { get; set; }
        public int Scale { get; set; }
        public string DetailLevel { get; set; }

        /// <summary>Thông tin về Level (có thể null nếu view không có level như Drafting View).</summary>
        public LevelProperties Level { get; set; }

        public string ScopeBox { get; set; }
        public string Purpose { get; set; }
    }

    /// <summary>
    /// Chứa thông tin về Level của View.
    /// Map với cú pháp {view.level.xxx} trong Pattern.
    /// </summary>
    public class LevelProperties
    {
        /// <summary>Tên đầy đủ của Level (VD: "Level 1").</summary>
        public string Name { get; set; }

        /// <summary>Tên viết tắt của Level (VD: "L1"). Được xử lý bởi ViewExtensions.</summary>
        public string Short { get; set; }

        /// <summary>Cao độ của Level.</summary>
        public double Elevation { get; set; }
    }
}