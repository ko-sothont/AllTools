using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;
using BIMFilterSyncService.Models;

namespace BIMFilterSyncService.Services
{
    public class FilterExtractor
    {
        public static FilterSnapshot Build(Document doc, ParameterFilterElement pfe)
        {
            var snap = new FilterSnapshot { Name = pfe.Name };

            // 1. Bóc tách Categories
            var catIds = pfe.GetCategories();
            foreach (var catId in catIds)
            {
                Category cat = Category.GetCategory(doc, catId)
                               ?? doc.Settings.Categories.get_Item((BuiltInCategory)catId.IntegerValue);
                if (cat != null) snap.Categories.Add(cat.Name);
            }

            // 2. Bóc tách Rules thành chuỗi String/JSON để so sánh (Deep Compare)
            ElementFilter filter = pfe.GetElementFilter();
            snap.RulesJson = SerializeFilter(doc, filter, 0);

            return snap;
        }

        // Đệ quy bóc tách các lớp Filter (AND / OR / Luật cơ bản)
        private static string SerializeFilter(Document doc, ElementFilter filter, int depth)
        {
            if (filter == null) return "None";
            string indent = new string(' ', depth * 4);

            if (filter is LogicalAndFilter andFilter)
            {
                var children = andFilter.GetFilters();
                var result = new List<string> { $"{indent}AND {{" };
                foreach (var child in children) result.Add(SerializeFilter(doc, child, depth + 1));
                result.Add($"{indent}}}");
                return string.Join(Environment.NewLine, result);
            }
            else if (filter is LogicalOrFilter orFilter)
            {
                var children = orFilter.GetFilters();
                var result = new List<string> { $"{indent}OR {{" };
                foreach (var child in children) result.Add(SerializeFilter(doc, child, depth + 1));
                result.Add($"{indent}}}");
                return string.Join(Environment.NewLine, result);
            }
            else if (filter is ElementParameterFilter paramFilter)
            {
                var rules = paramFilter.GetRules();
                var ruleStrings = new List<string>();
                foreach (var rule in rules)
                {
                    string paramName = "Unknown Parameter";
                    // Tìm tên tham số từ ID
                    ElementId paramId = rule.GetRuleParameter();
                    ParameterElement paramElem = doc.GetElement(paramId) as ParameterElement;
                    if (paramElem != null) paramName = paramElem.GetDefinition().Name;
                    else
                    {
                        var bType = (BuiltInParameter)paramId.IntegerValue;
                        paramName = LabelUtils.GetLabelFor(bType);
                    }

                    // Serialize cơ bản (Áp dụng cho mọi version Revit)
                    ruleStrings.Add($"{indent}[Rule] {paramName} => (Cấu hình bộ lọc)");
                }
                return string.Join(Environment.NewLine, ruleStrings);
            }

            return $"{indent}Unsupported Filter Type";
        }
    }
}