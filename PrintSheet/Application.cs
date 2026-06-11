using JetBrains.Annotations;
using Nice3point.Revit.Extensions.UI;
using Nice3point.Revit.Toolkit.External;
using PrintSheet.Commands;

namespace PrintSheet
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
            var panel = Application.CreatePanel("Commands", "PrintSheet");

            panel.AddPushButton<StartupCommand>("Execute")
                .SetImage("/PrintSheet;component/Resources/Icons/RibbonIcon16.png")
                .SetLargeImage("/PrintSheet;component/Resources/Icons/RibbonIcon32.png");
        }
    }
}