using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BIMSheetResequencer.Models
{
    public class ResequenceOptions : ObservableObject
    {
        private bool _autoResequence = false; // Mặc định tắt chạy ngầm cho an toàn
        public bool AutoResequence
        {
            get => _autoResequence;
            set => SetProperty(ref _autoResequence, value);
        }

        private bool _preservePrefix = true; // Phân nhóm đếm theo Bộ môn (A-, S-, M-)
        public bool PreservePrefix
        {
            get => _preservePrefix;
            set => SetProperty(ref _preservePrefix, value);
        }

        private int _startNumber = 1; // Số đếm bắt đầu
        public int StartNumber
        {
            get => _startNumber;
            set => SetProperty(ref _startNumber, value);
        }

        private int _step = 1; // Bước nhảy
        public int Step
        {
            get => _step;
            set => SetProperty(ref _step, value);
        }
    }
}