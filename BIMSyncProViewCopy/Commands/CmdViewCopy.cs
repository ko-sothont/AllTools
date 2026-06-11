using Autodesk.Revit.Attributes;
using Nice3point.Revit.Toolkit.External;

// 1. Đổi namespace ở đây cho khớp với tên Project thực tế (không có dấu chấm)
using BIMSyncProViewCopy.ViewModels;
using BIMSyncProViewCopy.Views;

// 2. Đổi namespace gốc
namespace BIMSyncProViewCopy
{
    [Transaction(TransactionMode.Manual)]
    public class CmdViewCopy : ExternalCommand
    {
        public override void Execute()
        {
            // 3. Gọi đúng tên Class ViewModel dài mà chúng ta đã tạo
            var viewModel = new BIMSyncProViewCopyViewModel(UiApplication);

            // 4. Gọi đúng tên Class View XAML mà chúng ta đã tạo
            var window = new BIMSyncProViewCopyView
            {
                DataContext = viewModel
            };

            // Khóa màn hình Revit trong lúc mở cửa sổ
            window.ShowDialog();
        }
    }
}