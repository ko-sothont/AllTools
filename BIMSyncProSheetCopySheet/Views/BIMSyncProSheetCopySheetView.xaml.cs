using System.Windows;
using BIMSyncProSheetCopy.ViewModels;

namespace BIMSyncProSheetCopy.Views
{
    public partial class BIMSyncProSheetCopySheetView : Window
    {
        public BIMSyncProSheetCopySheetView()
        {
            InitializeComponent();
        }

        public BIMSyncProSheetCopySheetView(BIMSyncProSheetCopySheetViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}