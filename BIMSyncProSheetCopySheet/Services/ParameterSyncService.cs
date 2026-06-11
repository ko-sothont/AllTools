using System;
using System.Collections.Generic;
using System.IO;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;

namespace BIMSyncProSheetCopy.Services
{
    public class ParameterSyncService
    {
        public void SyncSheetParameters(Document sourceDoc, Document targetDoc, List<ElementId> sheetIds)
        {
            Application app = sourceDoc.Application;
            string originalSPFile = app.SharedParametersFilename; // Lưu lại file SP cũ của máy user
            string tempSPFile = Path.GetTempFileName() + ".txt";  // Tạo file SP nháp

            try
            {
                // 1. Tạo file Shared Parameter tạm thời
                File.WriteAllText(tempSPFile, "");
                app.SharedParametersFilename = tempSPFile;
                DefinitionFile defFile = app.OpenSharedParameterFile();
                if (defFile == null) return;

                DefinitionGroup group = defFile.Groups.Create("BIMSyncPro_Temp");

                // 2. Thu thập các biến tự tạo (Custom Parameters) từ file Nguồn
                var customParams = new Dictionary<string, Parameter>();
                foreach (var id in sheetIds)
                {
                    var sheet = sourceDoc.GetElement(id) as ViewSheet;
                    if (sheet == null) continue;

                    foreach (Parameter p in sheet.Parameters)
                    {
                        // Nếu ID > 0 thì đây là biến tự tạo (không phải biến mặc định hệ thống của Revit)
                        if (p.Id.IntegerValue > 0 && !customParams.ContainsKey(p.Definition.Name))
                        {
                            customParams[p.Definition.Name] = p;
                        }
                    }
                }

                // 3. Nạp (Bind) các biến này sang file Đích
                using (Transaction t = new Transaction(targetDoc, "Sync Sheet Parameters"))
                {
                    t.Start();
                    CategorySet catSet = app.Create.NewCategorySet();
                    Category sheetCat = targetDoc.Settings.Categories.get_Item(BuiltInCategory.OST_Sheets);
                    catSet.Insert(sheetCat);

                    BindingMap bindingMap = targetDoc.ParameterBindings;

                    foreach (var kvp in customParams)
                    {
                        Parameter sourceParam = kvp.Value;
                        string paramName = sourceParam.Definition.Name;

                        // Kiểm tra xem file Đích đã có biến này chưa
                        if (IsParameterBound(bindingMap, paramName)) continue;

                        try
                        {
                            // Tạo định nghĩa biến (API Revit 2024)
                            ExternalDefinitionCreationOptions opt = new ExternalDefinitionCreationOptions(paramName, sourceParam.Definition.GetDataType());
                            Definition def = group.Definitions.Create(opt);

                            // Gán (Bind) vào Sheet (dưới dạng Instance Parameter)
                            InstanceBinding binding = app.Create.NewInstanceBinding(catSet);
                            bindingMap.Insert(def, binding, sourceParam.Definition.GetGroupTypeId());
                        }
                        catch { /* Bỏ qua nếu có lỗi định nghĩa */ }
                    }
                    t.Commit();
                }
            }
            finally
            {
                // 4. Trả lại hiện trạng và dọn rác
                app.SharedParametersFilename = originalSPFile;
                if (File.Exists(tempSPFile)) File.Delete(tempSPFile);
            }
        }

        private bool IsParameterBound(BindingMap map, string name)
        {
            DefinitionBindingMapIterator it = map.ForwardIterator();
            while (it.MoveNext())
            {
                if (it.Key.Name == name) return true;
            }
            return false;
        }
    }
}