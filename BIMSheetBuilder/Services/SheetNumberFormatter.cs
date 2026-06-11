using System;
using System.Text.RegularExpressions;

namespace BIMSheetBuilder.Services
{
    public class SheetNumberFormatter
    {
        public string Format(string template, int index, string level, string zone, string discipline)
        {
            if (string.IsNullOrEmpty(template)) return $"Sheet-{index}";

            string result = template;

            // 1. Dịch các Token tĩnh (Text)
            result = result.Replace("{level}", level ?? "None");

            // Xử lý {level.short} (Ví dụ: "Level 1" -> "L1")
            string levelShort = (level != null && level.Contains(" "))
                ? level.Replace("Level ", "L")
                : (level ?? "None");
            result = result.Replace("{level.short}", levelShort);

            result = result.Replace("{zone}", zone ?? "Z");
            result = result.Replace("{discipline}", discipline ?? "GEN");
            result = result.Replace("{date}", DateTime.Now.ToString("yyyyMMdd"));
            result = result.Replace("{date:yyyy-MM-dd}", DateTime.Now.ToString("yyyy-MM-dd"));

            // 2. Dịch Token biến đổi động {index} và {index:000} (Padding tự động)
            // Pattern giải thích: Tìm "{index", sau đó có thể có ":000", rồi kết thúc bằng "}"
            var indexMatch = Regex.Match(result, @"\{index(?::(0+))?\}");
            if (indexMatch.Success)
            {
                string padFormat = indexMatch.Groups[1].Value;
                // Nếu User nhập {index:000}, length = 3 -> PadLeft(3, '0') -> "001"
                string indexStr = string.IsNullOrEmpty(padFormat)
                    ? index.ToString()
                    : index.ToString().PadLeft(padFormat.Length, '0');

                result = result.Replace(indexMatch.Value, indexStr);
            }

            return result;
        }
    }
}