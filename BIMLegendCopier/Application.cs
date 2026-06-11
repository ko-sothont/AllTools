using BIMLegendCopier.Commands;
using Nice3point.Revit.Extensions.UI;
using Nice3point.Revit.Toolkit.External;

namespace BIMLegendCopier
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
            var panel = Application.CreatePanel("Commands", "BIMLegendCopier");

            panel.AddPushButton<StartupCommand>("Execute")
                .SetImage("/BIMLegendCopier;component/Resources/Icons/RibbonIcon16.png")
                .SetLargeImage("/BIMLegendCopier;component/Resources/Icons/RibbonIcon32.png");
        }
    }
}