using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace BIMFilterSyncService.Models
{
    public class FilterDiffResult
    {
        public FilterSnapshot Source { get; set; }
        public FilterSnapshot Target { get; set; }

        public DiffStatus Status { get; set; }

        // Gắn binding từ ComboBox trên giao diện vào đây
        public SyncAction SelectedAction { get; set; }

        public List<string> CategoriesAdded { get; set; } = new List<string>();
        public List<string> CategoriesRemoved { get; set; } = new List<string>();
        public string RulesDiffText { get; set; }

        public bool IsIdentical => Status == DiffStatus.Same;
    }
}
