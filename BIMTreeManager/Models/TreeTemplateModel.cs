using System;
using System.Collections.Generic;

namespace BIMTreeManager.Models
{
    /// <summary>
    /// Model lưu trữ cấu hình Cây phân cấp để xuất/nhập file JSON (FR-1)
    /// </summary>
    public class TreeTemplateModel
    {
        // Tên của Template (Vd: "Thống kê Cửa theo Level", "Quản lý Cột dầm")
        public string TemplateName { get; set; }

        // Ngày tạo template để hiển thị trong UI quản lý
        public DateTime CreatedDate { get; set; }

        // Mô tả ngắn gọn về template
        public string Description { get; set; }

        // Chuỗi Parameter theo thứ tự từ trên xuống dưới
        // Ví dụ: [ "Category", "Level", "Family and Type" ]
        public List<string> HierarchyParameters { get; set; }

        public TreeTemplateModel()
        {
            HierarchyParameters = new List<string>();
            CreatedDate = DateTime.Now;
        }
    }
}