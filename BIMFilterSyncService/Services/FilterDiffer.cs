using System;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using BIMFilterSyncService.Models;

namespace BIMFilterSyncService.Services
{
    public class FilterDiffer
    {
        public static FilterDiffResult Compare(FilterSnapshot src, FilterSnapshot tgt)
        {
            var result = new FilterDiffResult
            {
                Source = src,
                Target = tgt,
                Status = DiffStatus.Same // Mặc định cho là giống nhau, sẽ test ở dưới
            };

            // 1. SO SÁNH CATEGORIES
            var srcCats = src.Categories != null ? src.Categories.OrderBy(c => c).ToList() : new List<string>();
            var tgtCats = tgt.Categories != null ? tgt.Categories.OrderBy(c => c).ToList() : new List<string>();

            // Tìm ra các Category bị thêm hoặc bớt
            result.CategoriesAdded = srcCats.Except(tgtCats).ToList();
            result.CategoriesRemoved = tgtCats.Except(srcCats).ToList();

            bool categoriesChanged = result.CategoriesAdded.Any() || result.CategoriesRemoved.Any();

            // 2. SO SÁNH RULES (Luật lọc)
            // Bằng cách so sánh chuỗi JSON chuẩn hóa, ta có thể Deep-Compare cực nhanh
            bool rulesChanged = !string.Equals(src.RulesJson, tgt.RulesJson, StringComparison.OrdinalIgnoreCase);

            // 3. KẾT LUẬN & XUẤT BÁO CÁO (DIFF TEXT)
            if (categoriesChanged || rulesChanged)
            {
                result.Status = DiffStatus.Different;

                var diffText = new StringBuilder();

                if (categoriesChanged)
                {
                    diffText.AppendLine("=== KHÁC BIỆT CATEGORY ===");
                    foreach (var c in result.CategoriesAdded) diffText.AppendLine($"+ Thêm: {c}");
                    foreach (var c in result.CategoriesRemoved) diffText.AppendLine($"- Xóa bỏ: {c}");
                    diffText.AppendLine();
                }

                if (rulesChanged)
                {
                    diffText.AppendLine("=== KHÁC BIỆT RULES LỌC ===");
                    diffText.AppendLine("[Bản chuẩn]: " + (string.IsNullOrEmpty(src.RulesJson) ? "Trống" : src.RulesJson));
                    diffText.AppendLine("[Bản đích]: " + (string.IsNullOrEmpty(tgt.RulesJson) ? "Trống" : tgt.RulesJson));
                }

                result.RulesDiffText = diffText.ToString().Trim();
            }

            return result;
        }
    }
}