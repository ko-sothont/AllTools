using BIMViewClassifier.Commands;
using Nice3point.Revit.Extensions.UI;
using Nice3point.Revit.Toolkit.External;

namespace BIMViewClassifier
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
            var panel = Application.CreatePanel("Commands", "BIMViewClassifier");

            panel.AddPushButton<StartupCommand>("Execute")
                .SetImage("/BIMViewClassifier;component/Resources/Icons/RibbonIcon16.png")
                .SetLargeImage("/BIMViewClassifier;component/Resources/Icons/RibbonIcon32.png");
        }
    }
}