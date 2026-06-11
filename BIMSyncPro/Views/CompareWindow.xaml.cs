using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using BIMSyncPro.ViewModels;

namespace BIMSyncPro.Views
{
    public partial class CompareWindow : Window
    {
        public CompareWindow(CompareViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel; // Gắn Compare ViewModel vào Cửa sổ So sánh
        }
    }
}