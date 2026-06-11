using Nice3point.Revit.Toolkit.External;
using SteelVisibility.Commands;

namespace SteelVisibility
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
            var panel = Application.CreatePanel("Commands", "SteelVisibility");

            panel.AddPushButton<StartupCommand>("Execute")
                .SetImage("/SteelVisibility;component/Resources/Icons/RibbonIcon16.png")
                .SetLargeImage("/SteelVisibility;component/Resources/Icons/RibbonIcon32.png");
        }
    }
}