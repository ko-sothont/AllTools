using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using BIMSyncProViewCopy.Models;

namespace BIMSyncProViewCopy.ViewModels
{
    // Class hỗ trợ lưu dữ liệu View để hiển thị lên ListBox
    public class ViewItem
    {
        public string Name { get; set; }
        public ElementId Id { get; set; }
        public override string ToString() => Name;
    }

    public partial class BIMSyncProViewCopyViewModel : ObservableObject
    {
        private readonly UIApplication _uiApp;
        private Document _sourceDoc;
        private Document _targetDoc;

        [ObservableProperty]
        private string _status = "Đang tải dữ liệu...";

        [ObservableProperty]
        private ObservableCollection<ViewItem> _availableViews = new ObservableCollection<ViewItem>();

        public BIMSyncProViewCopyViewModel(UIApplication uiApp)
        {
            _uiApp = uiApp;
            LoadRealViews();
        }

        private void LoadRealViews()
        {
            _targetDoc = _uiApp.ActiveUIDocument.Document;

            // Tìm file thứ 2 đang mở để làm file Nguồn
            _sourceDoc = _uiApp.Application.Documents.Cast<Document>()
                .FirstOrDefault(d => d.Title != _targetDoc.Title && !d.IsLinked);

            if (_sourceDoc == null)
            {
                Status = "Lỗi: Hãy mở thêm 1 file Revit để lấy dữ liệu!";
                return;
            }

            // Lấy danh sách View THẬT từ file nguồn (Loại bỏ các View hệ thống/Template)
            var views = new FilteredElementCollector(_sourceDoc)
                .OfClass(typeof(View))
                .Cast<View>()
                .Where(v => !v.IsTemplate && v.ViewType != ViewType.Internal && v.ViewType != ViewType.ProjectBrowser && v.ViewType != ViewType.SystemBrowser)
                .OrderBy(v => v.ViewType.ToString())
                .ThenBy(v => v.Name);

            foreach (var v in views)
            {
                AvailableViews.Add(new ViewItem { Name = $"[{v.ViewType}] {v.Name}", Id = v.Id });
            }

            Status = $"Đã tải {AvailableViews.Count} views từ: {_sourceDoc.Title}";
        }

        // Truyền danh sách các item đang được bôi xanh (chọn) trên ListBox vào hàm này
        [RelayCommand]
        private void RunCopy(IList selectedItems)
        {
            if (_sourceDoc == null) return;

            if (selectedItems == null || selectedItems.Count == 0)
            {
                TaskDialog.Show("Cảnh báo", "Vui lòng chọn ít nhất 1 View để copy!");
                return;
            }

            Status = $"Đang tiến hành copy {selectedItems.Count} views...";

            // Chỉ trích xuất ID của các View đã được người dùng chọn
            List<ElementId> selectedIds = selectedItems.Cast<ViewItem>().Select(v => v.Id).ToList();

            var service = new ViewCopyService();
            int actualSuccess = service.Run(_sourceDoc, _targetDoc, selectedIds);

            Status = "Hoàn tất copy thành công!";
            TaskDialog.Show("Kết quả", $"Đã copy xong {selectedIds.Count} views. Vui lòng kiểm tra Project Browser.");
        }
    }
}