using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace BIMFilterSyncService.Models
{
    public class FilterSnapshot
    {
        public string Name { get; set; }
        public List<string> Categories { get; set; } = new List<string>();

        // Serialize các rule thành JSON để dễ dàng so sánh chuỗi (Deep Compare)
        public string RulesJson { get; set; }
    }
}