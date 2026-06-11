using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;

namespace BIMTreeManager.Views
{
    public partial class TreeConfigurationWindow : Window
    {
        public ObservableCollection<string> AvailableParams { get; set; }
        public ObservableCollection<string> SelectedParams { get; set; }

        public List<string> FinalHierarchy => SelectedParams.ToList();

        public TreeConfigurationWindow(List<string> currentHierarchy)
        {
            InitializeComponent();

            // Danh sách các biến phổ biến có thể dùng để gom nhóm
            var allPossibleParams = new List<string> { "Category", "Level", "Family", "Type", "Workset", "Room", "Material" };

            // Khởi tạo danh sách bên phải (đang chọn)
            SelectedParams = new ObservableCollection<string>(currentHierarchy);

            // Khởi tạo danh sách bên trái (còn lại)
            AvailableParams = new ObservableCollection<string>(allPossibleParams.Except(currentHierarchy));

            this.DataContext = this;
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            if (AvailableListBox.SelectedItem is string selected)
            {
                AvailableParams.Remove(selected);
                SelectedParams.Add(selected);
            }
        }

        private void BtnRemove_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedListBox.SelectedItem is string selected)
            {
                SelectedParams.Remove(selected);
                AvailableParams.Add(selected);
            }
        }

        private void BtnMoveUp_Click(object sender, RoutedEventArgs e)
        {
            int selectedIndex = SelectedListBox.SelectedIndex;
            if (selectedIndex > 0)
            {
                var item = SelectedParams[selectedIndex];
                SelectedParams.RemoveAt(selectedIndex);
                SelectedParams.Insert(selectedIndex - 1, item);
                SelectedListBox.SelectedIndex = selectedIndex - 1;
            }
        }

        private void BtnMoveDown_Click(object sender, RoutedEventArgs e)
        {
            int selectedIndex = SelectedListBox.SelectedIndex;
            if (selectedIndex >= 0 && selectedIndex < SelectedParams.Count - 1)
            {
                var item = SelectedParams[selectedIndex];
                SelectedParams.RemoveAt(selectedIndex);
                SelectedParams.Insert(selectedIndex + 1, item);
                SelectedListBox.SelectedIndex = selectedIndex + 1;
            }
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedParams.Count == 0)
            {
                MessageBox.Show("Bạn phải chọn ít nhất 1 cấp bậc để tạo cây!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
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