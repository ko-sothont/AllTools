using Nice3point.Revit.Extensions.UI;
using Nice3point.Revit.Toolkit.External;
using TypeDistributor.Commands;

namespace TypeDistributor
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
            var panel = Application.CreatePanel("Commands", "TypeDistributor");
            panel.AddPushButton<StartupCommand>("Execute")
                .SetImage("/TypeDistributor;component/Resources/Icons/RibbonIcon16.png")
                .SetLargeImage("/TypeDistributor;component/Resources/Icons/RibbonIcon32.png");
        }
    }
}