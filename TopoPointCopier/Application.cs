using Nice3point.Revit.Extensions.UI;
using Nice3point.Revit.Toolkit.External;
using TopoPointCopier.Commands;

namespace TopoPointCopier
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
            var panel = Application.CreatePanel("Commands", "TopoPointCopier");

            panel.AddPushButton<StartupCommand>("Execute")
                .SetImage("/TopoPointCopier;component/Resources/Icons/RibbonIcon16.png")
                .SetLargeImage("/TopoPointCopier;component/Resources/Icons/RibbonIcon32.png");
        }
    }
}