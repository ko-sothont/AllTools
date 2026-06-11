using BIMTreeManager.ViewModels;
using System.Windows;
using System.Windows.Controls;
using DataGridExtensions;

namespace BIMTreeManager.Views.Components
{
    public partial class ParameterDataGrid : UserControl
    {
        public ParameterDataGrid()
        {
            InitializeComponent();
            this.DataContextChanged += ParameterDataGrid_DataContextChanged;
        }

        private void ParameterDataGrid_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.OldValue is DataGridViewModel oldVM)
            {
                oldVM.OnRequestAddColumn -= ViewModel_OnRequestAddColumn;
                oldVM.OnResetColumns -= ViewModel_OnResetColumns;
                oldVM.OnRequestRemoveColumn -= ViewModel_OnRequestRemoveColumn;
            }
            if (e.NewValue is DataGridViewModel newVM)
            {
                newVM.OnRequestAddColumn += ViewModel_OnRequestAddColumn;
                newVM.OnResetColumns += ViewModel_OnResetColumns;
                newVM.OnRequestRemoveColumn += ViewModel_OnRequestRemoveColumn;
            }
        }

        private void ViewModel_OnResetColumns()
        {
            while (MainDataGrid.Columns.Count > 4)
            {
                MainDataGrid.Columns.RemoveAt(4);
            }
        }

        // Đã thêm biến bool isReadOnly vào hàm
        private void ViewModel_OnRequestAddColumn(string headerName, string dictionaryKey, bool isReadOnly)
        {
            foreach (var col in MainDataGrid.Columns)
            {
                if (col.Header.ToString() == headerName) return;
            }

            var textColumn = new DataGridTextColumn
            {
                Header = headerName,
                Binding = new System.Windows.Data.Binding($"DynamicParameters[{dictionaryKey}]")
                {
                    Mode = isReadOnly ? System.Windows.Data.BindingMode.OneWay : System.Windows.Data.BindingMode.TwoWay,
                    UpdateSourceTrigger = System.Windows.Data.UpdateSourceTrigger.PropertyChanged
                },
                // BÍ QUYẾT: Khóa cột ngay từ WPF để người dùng không gõ được
                IsReadOnly = isReadOnly,
                Width = DataGridLength.Auto
            };

            // ==========================================================
            // XỬ LÝ GIAO DIỆN: LÀM MỜ CHỮ CHO CỘT READ-ONLY
            // ==========================================================
            if (isReadOnly)
            {
                var textStyle = new Style(typeof(TextBlock));
                // Set màu xám cho chữ
                textStyle.Setters.Add(new Setter(TextBlock.ForegroundProperty, new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(148, 163, 184)))); // Màu Slate-400
                // Thêm in nghiêng cho dễ phân biệt (Tùy chọn)
                textStyle.Setters.Add(new Setter(TextBlock.FontStyleProperty, FontStyles.Italic));
                textStyle.Setters.Add(new Setter(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center));
                textStyle.Setters.Add(new Setter(TextBlock.MarginProperty, new Thickness(5, 0, 5, 0)));

                textColumn.ElementStyle = textStyle;
            }

            // Ép cột động tự tìm và khoác lên mình cái áo Checkbox Filter
            try
            {
                var checkboxTemplate = (ControlTemplate)this.FindResource("MultipleChoiceFilterTemplate");
                DataGridExtensions.DataGridFilterColumn.SetTemplate(textColumn, checkboxTemplate);
            }
            catch { }

            MainDataGrid.Columns.Add(textColumn);
        }
        private void ViewModel_OnRequestRemoveColumn(string headerName)
        {
            for (int i = 4; i < MainDataGrid.Columns.Count; i++)
            {
                if (MainDataGrid.Columns[i].Header.ToString() == headerName)
                {
                    MainDataGrid.Columns.RemoveAt(i);
                    break;
                }
            }
        }

        private void MainDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selectedIds = new System.Collections.Generic.List<Autodesk.Revit.DB.ElementId>();

            foreach (var item in MainDataGrid.SelectedItems)
            {
                if (item is BIMTreeManager.Models.ElementDataModel elementModel)
                {
                    selectedIds.Add(elementModel.Id);
                }
            }

            if (selectedIds.Count == 0) return;

            if (BIMTreeManager.Application.MainVM != null)
            {
                BIMTreeManager.Application.MainVM.HighlightElementsFromGrid(selectedIds);
            }
            else
            {
                System.Windows.MessageBox.Show("Biến MainVM trong Application chưa được khởi tạo!", "Debug");
            }
        }
    }
}