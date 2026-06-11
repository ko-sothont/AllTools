using JetBrains.Annotations;
using Nice3point.Revit.Extensions.UI;
using Nice3point.Revit.Toolkit.External;
using ViewStateCopier.Commands;

namespace ViewStateCopier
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
            var panel = Application.CreatePanel("Commands", "ViewStateCopier");

            panel.AddPushButton<StartupCommand>("Execute")
                .SetImage("/ViewStateCopier;component/Resources/Icons/RibbonIcon16.png")
                .SetLargeImage("/ViewStateCopier;component/Resources/Icons/RibbonIcon32.png");
        }
    }
}