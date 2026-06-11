using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using BIMFilterSyncService.Models;

namespace BIMFilterSyncService.Services
{
    public class FilterCreator
    {
        // ====================================================================
        // HÀNH ĐỘNG 1: TẠO MỚI (Dùng cho Add, Rename, và bước sau của Overwrite)
        // ====================================================================
        public static ElementId CreateFilterInTarget(Document doc, FilterSnapshot snap, string newName = null)
        {
            string finalName = string.IsNullOrEmpty(newName) ? snap.Name : newName;

            // 1. Ánh xạ Categories từ chuỗi Tên (string) sang ElementId của Target
            List<ElementId> categoryIds = new List<ElementId>();
            foreach (string catName in snap.Categories)
            {
                Category cat = GetCategoryByName(doc, catName);
                if (cat != null) categoryIds.Add(cat.Id);
            }

            // Nếu Target thiếu Categories (Vd chuyển từ file MEP sang file Kiến trúc) -> Skip
            if (!categoryIds.Any()) return ElementId.InvalidElementId;

            // 2. Dịch ngược chuỗi JSON thành ElementFilter của Revit
            ElementFilter rulesFilter = DeserializeElementFilter(snap.RulesJson, doc);

            // 3. Khởi tạo Filter
            ParameterFilterElement pfe = ParameterFilterElement.Create(doc, finalName, categoryIds, rulesFilter);
            return pfe.Id;
        }

        // ====================================================================
        // HÀNH ĐỘNG 2: XÓA ĐỂ GHI ĐÈ (Overwrite)
        // ====================================================================
        public static void DeleteFilter(Document doc, string filterName)
        {
            var existingFilter = new FilteredElementCollector(doc)
                .OfClass(typeof(ParameterFilterElement))
                .Cast<ParameterFilterElement>()
                .FirstOrDefault(f => f.Name.Equals(filterName, StringComparison.OrdinalIgnoreCase));

            if (existingFilter != null)
            {
                doc.Delete(existingFilter.Id);
            }
        }

        // ====================================================================
        // HÀNH ĐỘNG 3: GỘP (Merge)
        // ====================================================================
        public static ElementId MergeFilters(Document doc, string filterName, FilterSnapshot sourceSnap)
        {
            var targetPfe = new FilteredElementCollector(doc)
                .OfClass(typeof(ParameterFilterElement))
                .Cast<ParameterFilterElement>()
                .FirstOrDefault(f => f.Name.Equals(filterName, StringComparison.OrdinalIgnoreCase));

            if (targetPfe == null) return ElementId.InvalidElementId;

            // 1. Gộp Categories (Union)
            var mergedCatIds = new HashSet<ElementId>(targetPfe.GetCategories());
            foreach (string catName in sourceSnap.Categories)
            {
                Category cat = GetCategoryByName(doc, catName);
                if (cat != null) mergedCatIds.Add(cat.Id);
            }

            // 2. Gộp Rules (Trong Specs: Ưu tiên Rules của Source)
            ElementFilter mergedFilter = DeserializeElementFilter(sourceSnap.RulesJson, doc);

            // 3. Revit API không cho sửa Rules tại chỗ, ta phải Xóa cũ -> Tạo mới
            DeleteFilter(doc, filterName);
            ParameterFilterElement newPfe = ParameterFilterElement.Create(doc, filterName, mergedCatIds.ToList(), mergedFilter);

            return newPfe.Id;
        }

        // ====================================================================
        // CÁC HÀM BỔ TRỢ (HELPERS)
        // ====================================================================
        private static Category GetCategoryByName(Document doc, string name)
        {
            foreach (Category cat in doc.Settings.Categories)
            {
                if (cat.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) return cat;
            }
            return null;
        }

        public static ElementFilter DeserializeElementFilter(string rulesJson, Document doc)
        {
            if (string.IsNullOrEmpty(rulesJson)) return null;

            // TODO: (CHỜ FILTER EXTRACTOR) 
            // Chỗ này cực kỳ phức tạp vì liên quan đến Shared Parameter GUIDs.
            // Sẽ được ráp nối khi chúng ta hoàn thành file FilterExtractor.
            return null;
        }
    }
}