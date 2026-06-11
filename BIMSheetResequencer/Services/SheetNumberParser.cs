using System.Text.RegularExpressions;
using BIMSheetResequencer.Models;

namespace BIMSheetResequencer.Services
{
    public class SheetNumberParser
    {
        public ParsedSheetNumber Parse(string sheetNumber)
        {
            if (string.IsNullOrEmpty(sheetNumber))
                return new ParsedSheetNumber { OriginalNumber = sheetNumber, Prefix = sheetNumber, PadLength = 0, Suffix = "" };

            // Biểu thức chính quy: Nhóm 1 (Ký tự đầu), Nhóm 2 (Chữ số), Nhóm 3 (Ký tự cuối)
            Match match = Regex.Match(sheetNumber, @"^([^\d]*)(\d+)(.*)$");

            if (!match.Success)
            {
                // Nếu bản vẽ không chứa số nào cả (ví dụ: "BẢN VẼ BÌA")
                return new ParsedSheetNumber
                {
                    OriginalNumber = sheetNumber,
                    Prefix = sheetNumber,
                    Number = null,
                    PadLength = 0,
                    Suffix = ""
                };
            }

            return new ParsedSheetNumber
            {
                OriginalNumber = sheetNumber,
                Prefix = match.Groups[1].Value,
                Number = int.Parse(match.Groups[2].Value),
                PadLength = match.Groups[2].Value.Length, // Lưu lại độ dài (Ví dụ: "001" thì PadLength = 3)
                Suffix = match.Groups[3].Value
            };
        }
    }
}