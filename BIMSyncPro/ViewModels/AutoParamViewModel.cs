using System.IO;
using System.Windows;
using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BIMSyncPro.ViewModels
{
    // Tên class phải là AutoParamViewModel
    public partial class AutoParamViewModel : ObservableObject
    {
        private readonly Document _doc;
        private readonly Autodesk.Revit.ApplicationServices.Application _app;

        [ObservableProperty]
        private string parameterFilePath = @"C:\BIMSyncPro\StandardParams.txt";

        public AutoParamViewModel(Document doc, Autodesk.Revit.ApplicationServices.Application app)
        {
            _doc = doc;
            _app = app;
        }

        [RelayCommand]
        private void SyncParameters()
        {
            // 1. Kiểm tra nếu file mặc định KHÔNG tồn tại, mở bảng cho User tự chọn
            if (!File.Exists(ParameterFilePath))
            {
                Microsoft.Win32.OpenFileDialog openFileDialog = new Microsoft.Win32.OpenFileDialog();
                openFileDialog.Title = "Chọn file Shared Parameter chuẩn (.txt)";
                openFileDialog.Filter = "Text files (*.txt)|*.txt";

                // Nếu user chọn file và bấm OK
                if (openFileDialog.ShowDialog() == true)
                {
                    ParameterFilePath = openFileDialog.FileName; // Cập nhật lại đường dẫn mới
                }
                else
                {
                    // Nếu user bấm Cancel, dừng lệnh
                    return;
                }
            }

            // 2. Chạy logic Bind Parameter (Giữ nguyên như cũ)
            _app.SharedParametersFilename = ParameterFilePath;
            DefinitionFile defFile = _app.OpenSharedParameterFile();

            if (defFile == null) return;

            CategorySet catSet = _app.Create.NewCategorySet();
            catSet.Insert(_doc.Settings.Categories.get_Item(BuiltInCategory.OST_Views));
            catSet.Insert(_doc.Settings.Categories.get_Item(BuiltInCategory.OST_Sheets));

            using (Transaction t = new Transaction(_doc, "Sync Shared Parameters"))
            {
                t.Start();
                int count = 0;
                foreach (DefinitionGroup group in defFile.Groups)
                {
                    foreach (Definition definition in group.Definitions)
                    {
                        if (_doc.ParameterBindings.Contains(definition)) continue;

                        InstanceBinding binding = _app.Create.NewInstanceBinding(catSet);
                        _doc.ParameterBindings.Insert(definition, binding, BuiltInParameterGroup.PG_DATA);
                        count++;
                    }
                }
                t.Commit();
                MessageBox.Show($"Đã gán thành công {count} tham số dự án vào View và Sheet!", "Hoàn tất");
            }
        }
    }
}