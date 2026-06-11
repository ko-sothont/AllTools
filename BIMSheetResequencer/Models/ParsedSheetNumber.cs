using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BIMSheetResequencer.Models
{
    public class ParsedSheetNumber
    {
        // Ví dụ gốc: "ARC-001a"
        public string OriginalNumber { get; set; }

        // "ARC-"
        public string Prefix { get; set; }

        // 1
        public int? Number { get; set; }

        // 3 (Do có 3 chữ số 001)
        public int PadLength { get; set; }

        // "a"
        public string Suffix { get; set; }

        // Hàm tiện ích: Ghép các mảnh lại thành một số hiệu hoàn chỉnh (C3 Specs)
        public string Format(int? newNumber = null)
        {
            int numToFormat = newNumber ?? Number ?? 0;

            // PadLeft(3, '0') sẽ biến số 2 thành "002"
            string paddedNumber = numToFormat.ToString().PadLeft(PadLength, '0');

            return $"{Prefix}{paddedNumber}{Suffix}";
        }
    }
}