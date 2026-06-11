using System;
using Autodesk.Revit.UI;
using BIMFilterSyncService.Commands;
using Nice3point.Revit.Extensions.UI;
using Nice3point.Revit.Toolkit.External;

namespace BIMFilterSyncService
{
    public class Application : ExternalApplication
    {
        public override void OnStartup()
        {
            // Chỉ cần tạo Ribbon, không cần Host.Start nữa
            CreateRibbon();
        }

        public override void OnShutdown()
        {
            // Không cần Host.Stop
        }

        private void CreateRibbon()
        {
            var panel = Application.CreatePanel("Filter Sync", "BIMSync Pro");

            panel.AddPushButton<StartupCommand>("Sync\nFilters")
                .SetLargeImage("Resources/Icons/icon.png"); // Nếu chưa có icon, bạn có thể comment dòng này lại để test trước
        }
    }
}