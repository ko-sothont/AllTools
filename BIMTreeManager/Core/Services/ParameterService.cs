using Autodesk.Revit.DB;
using System;

namespace BIMTreeManager.Core.Services
{
    public class ParameterService
    {
        /// <summary>
        /// Trích xuất giá trị Parameter dưới dạng chuỗi (String) để làm tên Node cho cây
        /// </summary>
        public string GetParameterValueForGrouping(Element el, string parameterName)
        {
            // 1. Xử lý các Calculated/Heuristic Parameter (FR-1)
            switch (parameterName)
            {
                case "Category":
                    return el.Category?.Name ?? "Uncategorized";
                case "Level":
                    if (el.LevelId != ElementId.InvalidElementId)
                    {
                        var level = el.Document.GetElement(el.LevelId) as Level;
                        return level?.Name ?? "No Level";
                    }
                    return "No Level";
                case "Workset":
                    var worksetTable = el.Document.GetWorksetTable();
                    var workset = worksetTable.GetWorkset(el.WorksetId);
                    return workset?.Name ?? "No Workset";
                case "Type":
                case "Family and Type":
                    var typeEl = el.GetElementType();
                    return typeEl?.Name ?? el.Name;
            }

            // 2. Tìm trong Instance Parameters
            Parameter param = el.LookupParameter(parameterName);
            if (param != null && param.HasValue)
            {
                return GetStringValue(param);
            }

            // 3. Tìm trong Type Parameters
            Element typeElement = el.GetElementType();
            if (typeElement != null)
            {
                Parameter typeParam = typeElement.LookupParameter(parameterName);
                if (typeParam != null && typeParam.HasValue)
                {
                    return GetStringValue(typeParam);
                }
            }

            return "<Empty>";
        }

        /// <summary>
        /// Đọc giá trị Parameter một cách an toàn đa phiên bản (NFR-4)
        /// </summary>
        private string GetStringValue(Parameter param)
        {
            // Trả về giá trị định dạng chuẩn của Revit (vd: có sẵn đơn vị mm, m3)
            string valueString = param.AsValueString();
            if (!string.IsNullOrEmpty(valueString)) return valueString;

            // Nếu AsValueString null, đọc theo kiểu dữ liệu gốc
            switch (param.StorageType)
            {
                case StorageType.String:
                    return param.AsString();
                case StorageType.Double:
                    return param.AsDouble().ToString("0.##");
                case StorageType.Integer:
                    return param.AsInteger().ToString();
                case StorageType.ElementId:
                    Element el = param.Element.Document.GetElement(param.AsElementId());
                    return el?.Name ?? param.AsElementId().IntegerValue.ToString();
                default:
                    return "Unknown";
            }

            // Cổng API cho tương lai: NFR-4 (Multi-versioning)
            // #if REVIT2024_OR_GREATER
            // ForgeTypeId dataType = param.Definition.GetDataType();
            // #endif
        }
    }
}