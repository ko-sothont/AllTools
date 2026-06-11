using System;
using System.Reflection;
using System.Text.RegularExpressions;
using BIMViewClassifier.Models;
using BIMViewClassifier.Services.Interfaces;

namespace BIMViewClassifier.Services
{
    public class NamingPatternEngine : INamingPatternEngine
    {
        public string Resolve(string template, ViewContext context)
        {
            if (string.IsNullOrEmpty(template)) return string.Empty;

            string result = template;
            // Pattern tìm các token dạng {path | default: value}
            var matches = Regex.Matches(template, @"\{([^}]+)\}");

            foreach (Match match in matches)
            {
                string rawToken = match.Groups[1].Value;
                var parts = rawToken.Split('|');

                string path = parts[0].Trim();
                string defaultValue = parts.Length > 1 && parts[1].Trim().StartsWith("default:")
                                      ? parts[1].Split(':')[1].Trim()
                                      : null;

                string resolvedValue = ResolvePath(context, path);

                // Fallback nếu null
                if (string.IsNullOrEmpty(resolvedValue))
                {
                    resolvedValue = defaultValue ?? string.Empty;
                }

                result = result.Replace(match.Value, resolvedValue);
            }

            return result.Trim();
        }

        public bool MatchesPattern(string actualName, string expectedName)
        {
            if (string.IsNullOrEmpty(actualName) || string.IsNullOrEmpty(expectedName)) return false;

            string n1 = Normalize(actualName);
            string n2 = Normalize(expectedName);
            return n1 == n2;
        }

        private string Normalize(string s)
        {
            s = s.ToLowerInvariant();
            s = Regex.Replace(s, @"\s+", " "); // Rút gọn khoảng trắng thừa
            s = s.Trim();
            s = s.Replace(" - ", "-").Replace("_", "-");
            return s;
        }

        private string ResolvePath(object context, string path)
        {
            // Tách "view.level.name" thành mảng ["view", "level", "name"]
            string[] parts = path.Split('.');
            object currentObj = context;

            foreach (var part in parts)
            {
                if (currentObj == null) return null;

                var propInfo = currentObj.GetType().GetProperty(part, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);
                if (propInfo == null) return null;

                currentObj = propInfo.GetValue(currentObj);
            }

            return currentObj?.ToString();
        }
    }
}