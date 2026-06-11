using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;

namespace BIMSyncProSheetCopy.Services
{
    public class SharedParamSyncService
    {
        public void SyncSharedParametersAllCategories(Document sourceDoc, Document targetDoc, List<ElementId> sheetIds)
        {
            Application app = sourceDoc.Application;
            string originalSPFile = app.SharedParametersFilename;
            string tempSPFile = Path.GetTempFileName() + ".txt";

            try
            {
                // 1. Tạo file Shared Parameter tạm thời ngầm dưới nền
                File.WriteAllText(tempSPFile, "");
                app.SharedParametersFilename = tempSPFile;
                DefinitionFile defFile = app.OpenSharedParameterFile();
                if (defFile == null) return;

                DefinitionGroup group = defFile.Groups.Create("BIMSyncPro_Advanced_Temp");
                BindingMap sourceBindingMap = sourceDoc.ParameterBindings;
                BindingMap targetBindingMap = targetDoc.ParameterBindings;

                // 2. Thu thập các Custom Parameter xuất hiện trên các Sheet được chọn
                var customParams = new Dictionary<string, Parameter>();
                foreach (var id in sheetIds)
                {
                    var sheet = sourceDoc.GetElement(id) as ViewSheet;
                    if (sheet == null) continue;

                    foreach (Parameter p in sheet.Parameters)
                    {
                        if (p.Id.IntegerValue > 0 && !customParams.ContainsKey(p.Definition.Name))
                        {
                            customParams[p.Definition.Name] = p;
                        }
                    }
                }

                // 3. Tiến hành bóc tách cấu trúc và nạp (Bind) sang file Đích
                using (Transaction t = new Transaction(targetDoc, "Advanced Shared Param Sync"))
                {
                    t.Start();

                    foreach (var kvp in customParams)
                    {
                        Parameter srcParam = kvp.Value;
                        Definition srcDef = srcParam.Definition;
                        string paramName = srcDef.Name;

                        // Nếu file Đích đã có sẵn biến trùng tên này rồi -> Bỏ qua không bind đè
                        if (IsParameterBound(targetBindingMap, paramName)) continue;

                        // Lấy cấu trúc gom nhóm Category của biến này ở file Nguồn
                        CategorySet targetCatSet = app.Create.NewCategorySet();
                        ElementBinding srcBinding = sourceBindingMap.get_Item(srcDef) as ElementBinding;

                        if (srcBinding != null)
                        {
                            // ĐÂY CHÍNH LÀ PHÉP THUẬT: Sao chép toàn bộ các Category mà file gốc đang gán
                            foreach (Category cat in srcBinding.Categories)
                            {
                                // Tìm Category tương ứng ở file Đích dựa vào mã ID hệ thống (BuiltInCategory)
                                Category targetCat = targetDoc.Settings.Categories.get_Item(cat.BuiltInCategory);
                                if (targetCat != null)
                                {
                                    targetCatSet.Insert(targetCat);
                                }
                            }
                        }
                        else
                        {
                            // Phao cứu sinh: Nếu không tìm thấy cấu trúc cũ, mặc định gán cho duy nhất nhóm Sheets
                            Category sheetCat = targetDoc.Settings.Categories.get_Item(BuiltInCategory.OST_Sheets);
                            targetCatSet.Insert(sheetCat);
                        }

                        try
                        {
                            // Tạo định nghĩa biến mới tương thích Revit 2024+
                            ExternalDefinitionCreationOptions opt = new ExternalDefinitionCreationOptions(paramName, srcDef.GetDataType());
                            Definition newDef = group.Definitions.Create(opt);

                            // Tiến hành gán (Bind) chuẩn xác đa danh mục dưới dạng Instance Parameter sang file Đích
                            InstanceBinding newBinding = app.Create.NewInstanceBinding(targetCatSet);
                            targetBindingMap.Insert(newDef, newBinding, srcDef.GetGroupTypeId());
                        }
                        catch { }
                    }

                    t.Commit();
                }
            }
            finally
            {
                // 4. Trả lại file cấu hình gốc cho máy tính người dùng và xóa file tạm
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