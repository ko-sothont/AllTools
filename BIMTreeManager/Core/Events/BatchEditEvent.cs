using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using BIMTreeManager.Models;

namespace BIMTreeManager.Core.Events
{
    public static class BatchEditEvent
    {
        public static void Execute(UIApplication app, List<ElementDataModel> modifiedElements)
        {
            Document doc = app.ActiveUIDocument.Document;
            int successCount = 0;
            var pendingUIUpdates = new List<Action>();

            using (Transaction t = new Transaction(doc, "Cập nhật dữ liệu từ BIM Tree"))
            {
                t.Start();
                FailureHandlingOptions options = t.GetFailureHandlingOptions();
                options.SetFailuresPreprocessor(new WarningDiscarder());
                t.SetFailureHandlingOptions(options);

                var renamedTypes = new HashSet<ElementId>();
                var updatedTypeParams = new HashSet<string>();

                foreach (var item in modifiedElements)
                {
                    Element sourceElem = doc.GetElement(item.Id);
                    if (sourceElem == null) continue;

                    ElementId typeId = sourceElem.GetTypeId();
                    ElementType elemType = typeId != ElementId.InvalidElementId ? doc.GetElement(typeId) as ElementType : null;

                    // =======================================================
                    // 1. XỬ LÝ ĐỔI TÊN 
                    // =======================================================
                    try
                    {
                        string currentName = sourceElem.Name;
                        if (!string.IsNullOrEmpty(item.ElementName) && currentName != item.ElementName)
                        {
                            if (elemType != null)
                            {
                                if (!renamedTypes.Contains(typeId) && elemType.Name != item.ElementName)
                                {
                                    elemType.Name = item.ElementName;
                                    renamedTypes.Add(typeId);
                                    successCount++;

                                    foreach (var uiItem in modifiedElements)
                                    {
                                        Element uiElem = doc.GetElement(uiItem.Id);
                                        if (uiElem != null && uiElem.GetTypeId() == typeId)
                                        {
                                            pendingUIUpdates.Add(() => uiItem.ElementName = item.ElementName);
                                        }
                                    }
                                }
                            }
                            else
                            {
                                sourceElem.Name = item.ElementName;
                                successCount++;
                            }
                        }
                    }
                    catch { }

                    // =======================================================
                    // 2. XỬ LÝ PARAMETER ĐỘNG (CHUẨN HÓA TYPE & INSTANCE)
                    // =======================================================
                    if (item.DynamicParameters != null && item.DynamicParameters.Count > 0)
                    {
                        foreach (var kvp in item.DynamicParameters)
                        {
                            string paramName = kvp.Key;
                            string newValue = kvp.Value;

                            if (string.IsNullOrEmpty(newValue)) continue;

                            // TÌM INSTANCE PARAMETER TRƯỚC
                            Parameter instParam = sourceElem.LookupParameter(paramName);
                            if (instParam != null && !instParam.IsReadOnly)
                            {
                                // ĐÃ SỬA: LÀ INSTANCE THÌ CHỈ CẬP NHẬT ĐÚNG 1 ĐỐI TƯỢNG NÀY (Không quét vòng lặp nữa)
                                try
                                {
                                    if (SetParameterValue(instParam, newValue))
                                    {
                                        successCount++;
                                        pendingUIUpdates.Add(() => item.SetParameterValue(paramName, newValue));
                                    }
                                }
                                catch { }
                            }
                            // NẾU KHÔNG THẤY THÌ TÌM TRONG TYPE PARAMETER
                            else if (elemType != null)
                            {
                                Parameter typeParam = elemType.LookupParameter(paramName);
                                if (typeParam != null && !typeParam.IsReadOnly)
                                {
                                    string typeKey = $"{typeId.IntegerValue}_{paramName}";
                                    if (updatedTypeParams.Contains(typeKey)) continue;

                                    try
                                    {
                                        if (SetParameterValue(typeParam, newValue))
                                        {
                                            successCount++;
                                            updatedTypeParams.Add(typeKey); // Ghi sổ chống đè ngược

                                            // ĐÃ SỬA: LÀ TYPE THÌ PHẢI BÁO CHO TOÀN BỘ CÁC DÒNG CÙNG TYPE TRÊN BẢNG WPF CẬP NHẬT THEO
                                            foreach (var uiItem in modifiedElements)
                                            {
                                                Element uiElem = doc.GetElement(uiItem.Id);
                                                if (uiElem != null && uiElem.GetTypeId() == typeId)
                                                {
                                                    pendingUIUpdates.Add(() => uiItem.SetParameterValue(paramName, newValue));
                                                }
                                            }
                                        }
                                    }
                                    catch { }
                                }
                            }
                        }
                    }
                }

                TransactionStatus status = t.Commit();

                if (status == TransactionStatus.Committed)
                {
                    foreach (var update in pendingUIUpdates) update.Invoke();
                    app.ActiveUIDocument.RefreshActiveView();

                    if (successCount > 0)
                        TaskDialog.Show("Thành Công", $"Đã lưu vào Revit (Phân biệt chuẩn Instance và Type)!");
                }
            }
        }

        private static bool SetParameterValue(Parameter param, string newValue)
        {
            switch (param.StorageType)
            {
                case StorageType.String:
                    return param.Set(newValue);
                case StorageType.Integer:
                    if (param.SetValueString(newValue)) return true;
                    if (int.TryParse(newValue, out int intVal)) return param.Set(intVal);
                    break;
                case StorageType.Double:
                    // BÍ QUYẾT: SetValueString cho phép Revit tự động đọc hiểu chuỗi người dùng nhập (VD: "120 mm" hay "10 m2") 
                    // và tự quy đổi ngược về số nội bộ của Revit một cách hoàn hảo!
                    if (param.SetValueString(newValue)) return true;

                    // Dự phòng: Nếu người dùng lười, chỉ gõ số "120" trần trụi mà SetValueString không chịu, thì ép lưu số thô
                    if (double.TryParse(newValue, out double dblVal)) return param.Set(dblVal);
                    break;
            }
            return false;
        }

        private class WarningDiscarder : IFailuresPreprocessor
        {
            public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
            {
                failuresAccessor.DeleteAllWarnings();
                return FailureProcessingResult.Continue;
            }
        }
    }
}