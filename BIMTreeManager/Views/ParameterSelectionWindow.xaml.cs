using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace BIMTreeManager.Views
{
    // 1. THÊM BIẾN IsReadOnly VÀO ĐÂY
    public class ParamItem
    {
        public string Name { get; set; }
        public bool IsSelected { get; set; }
        public bool IsReadOnly { get; set; }
    }

    public partial class ParameterSelectionWindow : Window
    {
        public List<ParamItem> AvailableParams { get; set; }
        public List<string> FinalSelectedParams { get; private set; } = new List<string>();

        private readonly List<string> _fixedColumns = new List<string> { "Element ID", "Category", "Family", "Tên (Element Name)" };

        // 2. SỬA HÀM KHỞI TẠO: Nhận vào Dictionary (Tên -> IsReadOnly) thay vì List<string>
        public ParameterSelectionWindow(Dictionary<string, bool> allParamsWithReadonlyStatus, List<string> alreadyActiveParams)
        {
            InitializeComponent();
            AvailableParams = new List<ParamItem>();

            foreach (var kvp in allParamsWithReadonlyStatus)
            {
                string paramName = kvp.Key;
                bool isReadOnly = kvp.Value;

                bool isFixed = _fixedColumns.Contains(paramName);
                bool isDynamicActive = alreadyActiveParams != null && alreadyActiveParams.Contains(paramName);

                AvailableParams.Add(new ParamItem
                {
                    Name = paramName,
                    IsSelected = isFixed || isDynamicActive,
                    IsReadOnly = isReadOnly // Lưu trạng thái mờ chữ
                });
            }

            // Sắp xếp Alphabet cho đẹp
            AvailableParams = AvailableParams.OrderBy(x => x.Name).ToList();

            ParamListBox.ItemsSource = AvailableParams;

            if (AvailableParams.Count > 0 && AvailableParams.All(x => x.IsSelected))
            {
                ChkSelectAll.IsChecked = true;
            }
        }

        private void ChkSelectAll_Click(object sender, RoutedEventArgs e)
        {
            bool isChecked = ChkSelectAll.IsChecked == true;
            foreach (var item in AvailableParams)
            {
                item.IsSelected = isChecked;
            }
            ParamListBox.Items.Refresh();
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            FinalSelectedParams = AvailableParams
                .Where(x => x.IsSelected && !_fixedColumns.Contains(x.Name))
                .Select(x => x.Name)
                .ToList();

            this.DialogResult = true;
            this.Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}