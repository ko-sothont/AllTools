using Nice3point.Revit.Extensions.UI;
using Nice3point.Revit.Toolkit.External;
using RebarSplitter.Commands;

namespace RebarSplitter;

public class Application : ExternalApplication
{
    public override void OnStartup()
    {
        // Tạo một tab mới và panel mới trên Revit Ribbon
        var panel = Application.CreatePanel("Detailing Tools", "Rebar");

        // Thêm nút (Button) để kích hoạt StartupCommand
        var button = panel.AddPushButton<StartupCommand>("Split\nRebar");

        // Thêm đường dẫn icon nếu bạn có ảnh trong thư mục Resources/Icons
        button.SetImage("/RebarSplitter;component/Resources/Icons/RibbonIcon16.png");
        button.SetLargeImage("/RebarSplitter;component/Resources/Icons/RibbonIcon32.png");
        button.SetToolTip("Công cụ cắt nối thép tự động (sole, đồng trục, hở).");
    }

    public override void OnShutdown()
    {
        // Dọn dẹp tài nguyên (nếu cần)
    }
}