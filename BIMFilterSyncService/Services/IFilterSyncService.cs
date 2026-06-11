using System.Collections.Generic;
using Autodesk.Revit.DB;
using BIMFilterSyncService.Models;

namespace BIMFilterSyncService.Services
{
    public interface IFilterSyncService
    {
        // Phân tích và trả về danh sách khác biệt
        List<FilterDiffResult> GetDiffs(Document sourceDoc, Document targetDoc);

        // Thực thi các hành động mà người dùng đã chọn
        void ApplySync(Document sourceDoc, Document targetDoc, IEnumerable<FilterDiffResult> decisions);
    }
}