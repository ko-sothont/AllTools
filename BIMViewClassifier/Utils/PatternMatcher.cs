using System.Text.RegularExpressions;

namespace BIMViewClassifier.Utils
{
    public static class PatternMatcher
    {
        public static bool MatchesPattern(string actualName, string expectedName)
        {
            if (string.IsNullOrEmpty(actualName) || string.IsNullOrEmpty(expectedName))
                return false;

            string n1 = Normalize(actualName);
            string n2 = Normalize(expectedName);
            return n1 == n2;
        }

        public static string Normalize(string s)
        {
            s = s.ToLowerInvariant();
            s = Regex.Replace(s, @"\s+", " "); // Gộp khoảng trắng thừa
            s = s.Trim();
            s = s.Replace(" - ", "-").Replace("_", "-");
            return s;
        }
    }
}