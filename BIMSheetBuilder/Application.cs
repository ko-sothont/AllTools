using BIMSheetBuilder.Commands;
using Nice3point.Revit.Extensions.UI;
using Nice3point.Revit.Toolkit.External;

namespace BIMSheetBuilder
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
            var panel = Application.CreatePanel("Commands", "BIMSheetBuilder");

            panel.AddPushButton<StartupCommand>("Execute")
                .SetImage("/BIMSheetBuilder;component/Resources/Icons/RibbonIcon16.png")
                .SetLargeImage("/BIMSheetBuilder;component/Resources/Icons/RibbonIcon32.png");
        }
    }
}