using Autodesk.Revit.Attributes;
using Nice3point.Revit.Toolkit.External;
using BIMViewClassifier.Services;
using BIMViewClassifier.ViewModels;
using BIMViewClassifier.Views;

namespace BIMViewClassifier.Commands
{
    /// <summary>
    /// Entry point cho tính năng View Classifier.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class StartupCommand : ExternalCommand
    {
        public override void Execute()
        {
            // 1. Khởi tạo thủ công các Services (Manual DI)
            var configService = new RuleConfigService();
            var patternEngine = new NamingPatternEngine();

            // ClassificationEngine cần PatternEngine để chạy
            var classificationEngine = new ClassificationEngine(patternEngine);

            // 2. Khởi tạo ViewModel và bơm Services vào
            var viewModel = new BIMViewClassifierViewModel(classificationEngine, configService);

            // 3. Khởi tạo UI và bơm ViewModel vào
            var view = new BIMViewClassifierView(viewModel);

            // 4. Hiển thị cửa sổ
            view.ShowDialog();
        }
    }
}