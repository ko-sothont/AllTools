using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using BIMSyncPro.Models;

namespace BIMSyncPro.ViewModels
{
    public partial class CompareViewModel : ObservableObject
    {
        private readonly Document _targetDoc;
        private readonly Document _sourceDoc;

        public ObservableCollection<ViewTemplateModel> TemplateDifferences { get; set; } = new ObservableCollection<ViewTemplateModel>();

        public CompareViewModel(Document targetDoc, Document sourceDoc)
        {
            _targetDoc = targetDoc;
            _sourceDoc = sourceDoc;
            LoadDifferences();
        }

        private void LoadDifferences()
        {
            if (_sourceDoc == null) return;
            // Lấy danh sách Template từ file chuẩn (File A)
            var sourceTemplates = new FilteredElementCollector(_sourceDoc)
                .OfClass(typeof(View))
                .Cast<View>()
                .Where(v => v.IsTemplate)
                .ToList();

            foreach (var srcTemp in sourceTemplates)
            {
                // Tìm template tương ứng ở file B
                var targetTemp = new FilteredElementCollector(_targetDoc)
                    .OfClass(typeof(View))
                    .Cast<View>()
                    .FirstOrDefault(v => v.IsTemplate && v.Name == srcTemp.Name);

                bool hasDiff = false;
                string diffDetails = "Chưa có trong dự án"; // Mặc định nếu file B chưa có

                if (targetTemp != null)
                {
                    // So sánh Scale
                    if (srcTemp.Scale != targetTemp.Scale)
                    {
                        hasDiff = true;
                        diffDetails = $"Scale khác ({srcTemp.Scale} vs {targetTemp.Scale})";
                    }
                    // Bổ sung so sánh Filter, VG, View Range tại đây
                }
                else
                {
                    hasDiff = true;
                }

                if (hasDiff)
                {
                    TemplateDifferences.Add(new ViewTemplateModel
                    {
                        TemplateName = srcTemp.Name,
                        TemplateId = srcTemp.Id,
                        HasDifference = true,
                        DifferenceDetails = diffDetails,
                        SelectedAction = "Overwrite" // Mặc định là ghi đè
                    });
                }
            }
        }

        [RelayCommand]
        private void ExecuteSync(Window window)
        {
            var itemsToProcess = TemplateDifferences.Where(x => x.IsSelected && x.SelectedAction != "Skip").ToList();
            if (!itemsToProcess.Any()) return;

            using (Transaction t = new Transaction(_targetDoc, "Sync Templates from File A"))
            {
                t.Start();
                try
                {
                    foreach (var item in itemsToProcess)
                    {
                        var idList = new[] { item.TemplateId }.ToList();
                        CopyPasteOptions options = new CopyPasteOptions();

                        // Nếu chọn Overwrite, cấu hình options ghi đè
                        if (item.SelectedAction == "Overwrite")
                        {
                            options.SetDuplicateTypeNamesHandler(new CustomCopyHandler());
                        }

                        ElementTransformUtils.CopyElements(_sourceDoc, idList, _targetDoc, Transform.Identity, options);
                    }
                    t.Commit();
                    MessageBox.Show("Đã đồng bộ Template thành công!", "Hoàn tất");
                    window.Close();
                }
                catch (System.Exception ex)
                {
                    t.RollBack();
                    MessageBox.Show($"Lỗi đồng bộ: {ex.Message}");
                }
            }
        }
    }

    class CustomCopyHandler : IDuplicateTypeNamesHandler
    {
        public DuplicateTypeAction OnDuplicateTypeNamesFound(DuplicateTypeNamesHandlerArgs args)
            => DuplicateTypeAction.UseDestinationTypes;
    }
}