using System;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Events;
using Nice3point.Revit.Extensions.UI;
using Nice3point.Revit.Toolkit.External;
using BIMSheetResequencer.Commands;
using BIMSheetResequencer.Models;
using BIMSheetResequencer.Services;

namespace BIMSheetResequencer
{
    [UsedImplicitly]
    public class Application : ExternalApplication
    {
        // 1. Giữ nguyên khai báo tĩnh của bạn
        public static ResequenceOptions Options { get; } = new ResequenceOptions();
        public static SheetNumberParser Parser { get; } = new SheetNumberParser();
        public static ResequenceService ResequenceService { get; } = new ResequenceService(Parser);
        public static EventMonitorService EventMonitor { get; } = new EventMonitorService(ResequenceService, Options);

        // 2. Hàm Khởi động (void)
        public override void OnStartup()
        {
            // Dùng biến Application (chữ A viết hoa) do Nice3point cung cấp
            Application.ControlledApplication.DocumentChanged += EventMonitorService.OnDocumentChanged;

            // Gọi hàm tạo Ribbon
            CreateRibbon();

            // LƯU Ý: Không dùng return Result.Succeeded ở đây nữa!
        }

        // 3. Hàm Tắt Add-in (void)
        public override void OnShutdown()
        {
            // Rút tai nghe khi thoát
            Application.ControlledApplication.DocumentChanged -= EventMonitorService.OnDocumentChanged;
        }

        // 4. Tạo thanh công cụ Ribbon
        private void CreateRibbon()
        {
            var panel = Application.CreatePanel("Commands", "BIMSheetResequencer");

            panel.AddPushButton<StartupCommand>("Execute")
                .SetImage("/BIMSheetResequencer;component/Resources/Icons/RibbonIcon16.png")
                .SetLargeImage("/BIMSheetResequencer;component/Resources/Icons/RibbonIcon32.png");

            panel.AddPushButton<ToggleAutoSyncCommand>("Auto-Sync ON/OFF")
                .SetImage("/BIMSheetResequencer;component/Resources/Icons/RibbonIcon16.png")
                .SetLargeImage("/BIMSheetResequencer;component/Resources/Icons/RibbonIcon32.png");
        }
    }
}