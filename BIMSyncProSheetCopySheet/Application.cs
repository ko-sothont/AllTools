using BIMSyncProSheetCopy.Commands;
using Nice3point.Revit.Extensions.UI;
using Nice3point.Revit.Toolkit.External;

namespace BIMSyncProSheetCopySheet
{
    /// <summary>
    ///     Application entry point
    /// </summary>
    [UsedImplicitly]
    public class Application : ExternalApplication
    {
        public override void OnStartup()
        {
            CreateRibbon();
        }

        private void CreateRibbon()
        {
            var panel = Application.CreatePanel("Commands", "BIMSyncProSheetCopySheet");

            panel.AddPushButton<StartupCommand>("Execute")
                .SetImage("/BIMSyncProSheetCopySheet;component/Resources/Icons/RibbonIcon16.png")
                .SetLargeImage("/BIMSyncProSheetCopySheet;component/Resources/Icons/RibbonIcon32.png");
        }
    }
}