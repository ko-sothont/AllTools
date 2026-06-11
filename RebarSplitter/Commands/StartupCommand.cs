using System.Windows.Interop;
using Autodesk.Revit.Attributes;
using JetBrains.Annotations;
using Nice3point.Revit.Toolkit.External;
using RebarSplitter.Models;
using RebarSplitter.ViewModels;
using RebarSplitter.Views;
using RebarSplitter.Utils;

namespace RebarSplitter.Commands;

[UsedImplicitly]
[Transaction(TransactionMode.Manual)]
public class StartupCommand : ExternalCommand
{
    public override void Execute()
    {
        var eventWrapper = new RevitEventWrapper();
        var model = new RebarSplitterModel(UiDocument);

        // 1. BẮT BUỘC CHỌN THÉP TRƯỚC (Ẩn UI)
        // Lưu ý: Nếu isCutByLength đang mặc định là false, truyền false vào đây.
        bool hasPicked = model.PickTarget();

        // Nếu người dùng nhấn ESC, dừng toàn bộ lệnh
        if (!hasPicked) return;

        // 2. CHỌN XONG MỚI KHỞI TẠO UI
        var viewModel = new RebarSplitterViewModel(model, eventWrapper);
        var view = new RebarSplitterView(viewModel);

        viewModel.CloseAction = view.Close;
        viewModel.HideAction = view.Hide;
        viewModel.ShowAction = view.Show;

        view.Closed += (s, e) => eventWrapper.Raise(() => model.CancelSplit());
        new WindowInteropHelper(view) { Owner = Application.MainWindowHandle };

        // 3. VỪA HIỆN UI VỪA BẬT PREVIEW 3D TRÊN REVIT
        view.Closing += (s, e) =>
        {
            // Nếu chưa bấm Run và cũng chưa bấm Hủy (nghĩa là bấm dấu X)
            if (!viewModel.IsConfirmed)
            {
                e.Cancel = true; // Hủy lệnh đóng cửa sổ đột ngột
                viewModel.CancelCommand.Execute(null); // Tự động gọi lệnh dọn dẹp an toàn ở Bước 1
            }
        };
        view.Show();
    }
}