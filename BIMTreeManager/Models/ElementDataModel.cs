using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.Generic;
using System.ComponentModel;

namespace BIMTreeManager.Models
{
    /// <summary>
    /// Model đại diện cho 1 Element hiển thị trên bảng DataGrid (FR-3, FR-6)
    /// </summary>
    public partial class ElementDataModel : ObservableObject
    {
        public ElementId Id { get; set; }

        [ObservableProperty]
        private string _elementName;

        [ObservableProperty]
        private string _categoryName;

        [ObservableProperty]
        private string _familyName;

        // ĐÃ NÂNG CẤP: Dùng cái hộp từ điển có gắn loa phát thanh của riêng chúng ta
        public ObservableDictionary DynamicParameters { get; set; }

        public ElementDataModel()
        {
            DynamicParameters = new ObservableDictionary();
        }

        public void SetParameterValue(string paramName, string value)
        {
            // Nhờ có bộ phát loa bên dưới, chỉ cần gán giá trị là WPF tự động biết đường vẽ lên bảng!
            DynamicParameters[paramName] = value;
        }
    }

    /// <summary>
    /// BỘ CÔNG CỤ CHUYÊN TRỊ WPF DATAGRID: Ép WPF phải nhớ dữ liệu 2 chiều.
    /// Mỗi khi có chữ mới đi vào hoặc đi ra, nó sẽ phát loa báo cho giao diện biết!
    /// </summary>
    public class ObservableDictionary : Dictionary<string, string>, INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        // Ghi đè bộ lấy/cất dữ liệu của Dictionary gốc
        public new string this[string key]
        {
            get => base.ContainsKey(key) ? base[key] : "";
            set
            {
                base[key] = value;
                // Câu lệnh ma thuật (Item[]): Hét lên cho DataGrid biết "Tao vừa có dữ liệu mới ở cột này, cập nhật ngay!"
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
            }
        }
    }
}