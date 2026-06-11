using System;
using Autodesk.Revit.UI;
using Nice3point.Revit.Toolkit.External;
using Nice3point.Revit.Toolkit;

// 1. Khai báo using thư mục Commands để Visual Studio tìm thấy file StartupCommand.cs
using BIMSyncProViewCopy.Commands;
using Nice3point.Revit.Extensions.UI;

namespace BIMSyncProViewCopy
{
    // Lưu ý: Đổi tên class thành Application cho khớp với tên file Application.cs của bạn
    public class Application : ExternalApplication
    {
        public override void OnStartup()
        {
            string tabName = "BIMSync Pro";

            try
            {
                Application.CreateRibbonTab(tabName);
            }
            catch { /* Bỏ qua nếu Tab đã tồn tại */ }

            var panel = Application.CreateRibbonPanel(tabName, "1. Sao chép dữ liệu");

            // 2. SỬA Ở ĐÂY: Đổi <CmdViewCopy> thành <StartupCommand>
            var button = panel.AddPushButton<StartupCommand>("Copy\nViews");
            button.ToolTip = "Sao chép View từ dự án khác vào dự án hiện tại.";
        }
    }
}