using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BIMSheetBuilder.Models
{
    public class SheetCreationRule
    {
        // Nhóm & Tiêu chí lọc
        public GroupByRule GroupBy { get; set; } = GroupByRule.Level;

        // Đặt tên tự động (Token)
        public string NumberFormat { get; set; } = "{discipline}-{level.short}-{index:000}";
        public string NamePattern { get; set; } = "Mặt bằng {level}";

        // Khung tên
        public string TitleBlockName { get; set; }

        // Cấu hình xếp View (Auto Place)
        public bool AutoPlaceViews { get; set; } = true;
        public PlacementLayout Layout { get; set; } = PlacementLayout.SingleView;
        public int ViewsPerSheet { get; set; } = 1;
    }
}