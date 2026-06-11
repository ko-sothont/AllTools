using System;
using System.Windows;
using RebarSplitter.ViewModels;

namespace RebarSplitter.Views;

public partial class RebarSplitterView : Window
{
    public RebarSplitterView(RebarSplitterViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        // Chỉ cấp quyền Đóng (Close)
        viewModel.CloseAction = Close;
    }
}