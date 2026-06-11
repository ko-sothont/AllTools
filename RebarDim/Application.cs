using Nice3point.Revit.Extensions.UI;
using Nice3point.Revit.Toolkit.External;
using RebarDim.Commands;

namespace RebarDim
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
            var panel = Application.CreatePanel("Commands", "RebarDim");

            panel.AddPushButton<StartupCommand>("Execute")
                .SetImage("/RebarDim;component/Resources/Icons/RibbonIcon16.png")
                .SetLargeImage("/RebarDim;component/Resources/Icons/RibbonIcon32.png");
        }
    }
}