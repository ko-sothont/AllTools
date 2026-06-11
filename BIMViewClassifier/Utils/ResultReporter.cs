using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Autodesk.Revit.UI;
using BIMViewClassifier.Models;

namespace BIMViewClassifier.Utils
{
    public static class ResultReporter
    {
        public static void ExportToCsv(IEnumerable<ClassificationIssue> issues, string filePath)
        {
            var csv = new StringBuilder();
            csv.AppendLine("ViewId,ViewName,IssueType,Severity,CurrentValue,SuggestedValue");

            foreach (var issue in issues)
            {
                // Escape chuỗi CSV cơ bản
                string Clean(string input) => $"\"{input?.Replace("\"", "\"\"")}\"";

                csv.AppendLine($"{issue.ViewId},{Clean(issue.ViewName)},{issue.IssueType},{issue.Severity},{Clean(issue.CurrentValue)},{Clean(issue.SuggestedValue)}");
            }

            File.WriteAllText(filePath, csv.ToString(), Encoding.UTF8);
        }

        public static void ShowSummary(int fixedCount, int failedCount, int skippedCount, List<string> errorMessages)
        {
            var summary = new StringBuilder();
            summary.AppendLine("CLASSIFY VIEWS COMPLETED:");
            summary.AppendLine($"✓ Đã fix: {fixedCount} issues");
            summary.AppendLine($"○ Bỏ qua: {skippedCount} issues");
            summary.AppendLine($"✗ Failed: {failedCount} issues");

            if (failedCount > 0 && errorMessages != null)
            {
                summary.AppendLine("\nChi tiết lỗi:");
                foreach (var err in errorMessages)
                {
                    summary.AppendLine($"- {err}");
                }
            }

            TaskDialog.Show("Result Summary", summary.ToString());
        }
    }
}