using System.Windows;
using BIMSheetResequencer.ViewModels;

namespace BIMSheetResequencer.Views
{
    public partial class BIMSheetResequencerView : Window
    {
        public BIMSheetResequencerView(BIMSheetResequencerViewModel viewModel)
        {
            InitializeComponent();

            // Ép DataContext cho Giao diện
            this.DataContext = viewModel;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}