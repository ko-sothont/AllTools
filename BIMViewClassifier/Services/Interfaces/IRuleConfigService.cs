using BIMViewClassifier.Models;

namespace BIMViewClassifier.Services.Interfaces
{
    public interface IRuleConfigService
    {
        ClassificationRules LoadRules(string filePath = null);
        void SaveRules(ClassificationRules rules, string filePath = null);
    }
}