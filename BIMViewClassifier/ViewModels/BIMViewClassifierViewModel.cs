using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Nice3point.Revit.Toolkit.External; // Sử dụng Context của Toolkit
using BIMViewClassifier.Models;
using BIMViewClassifier.Services.Interfaces;
using BIMViewClassifier.Utils;

namespace BIMViewClassifier.ViewModels
{
    public partial class BIMViewClassifierViewModel : ObservableObject
    {
        private readonly IClassificationEngine _engine;
        private readonly IRuleConfigService _configService;
        private Document _doc;

        [ObservableProperty]
        private ObservableCollection<IssueItemViewModel> _issues;

        [ObservableProperty]
        private string _summaryText;
        private bool _isAllSelected = true;

        // Viết tay Property thay vì dùng [ObservableProperty]
        public bool IsAllSelected
        {
            get => _isAllSelected;
            set
            {
                // Hàm SetProperty có sẵn trong ObservableObject, tự động update UI
                if (SetProperty(ref _isAllSelected, value))
                {
                    // Logic chạy ngay sau khi tick/bỏ tick Checkbox
                    if (Issues != null)
                    {
                        foreach (var item in Issues)
                        {
                            item.IsChecked = value;
                        }
                    }
                }
            }
        }

        public BIMViewClassifierViewModel(IClassificationEngine engine, IRuleConfigService configService)
        {
            _engine = engine;
            _configService = configService;
            Issues = new ObservableCollection<IssueItemViewModel>();

            // Lấy Document hiện tại qua Nice3point Toolkit
            _doc = Context.ActiveDocument;

            LoadAndAnalyze();
        }

        private void LoadAndAnalyze()
        {
            // 1. Load Rules
            var rules = _configService.LoadRules();

            // 2. Collect Views (Lấy tất cả View không phải là template)
            var views = new FilteredElementCollector(_doc)
                .OfClass(typeof(View))
                .Cast<View>()
                .Where(v => !v.IsTemplate)
                .ToList();

            // 3. Analyze
            var detectedIssues = _engine.AnalyzeViews(_doc, views, rules);

            // 4. Populate UI
            Issues.Clear();
            foreach (var issue in detectedIssues)
            {
                Issues.Add(new IssueItemViewModel(issue));
            }

            SummaryText = $"Found {Issues.Count} issues across {views.Count} views.";
        }

        [RelayCommand]
        private void ApplySelected(System.Windows.Window window)
        {
            var selectedItems = Issues.Where(x => x.IsChecked).ToList();
            ExecuteFixes(selectedItems);
            window?.Close(); // Đóng giao diện sau khi chạy xong
        }

        [RelayCommand]
        private void ApplyAll(System.Windows.Window window)
        {
            var allItems = Issues.ToList();
            ExecuteFixes(allItems);
            window?.Close();
        }

        [RelayCommand]
        private void ExportReport()
        {
            // Có thể dùng SaveFileDialog ở đây, tạm hardcode để demo
            string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string filePath = System.IO.Path.Combine(desktopPath, "ViewClassifierReport.csv");

            ResultReporter.ExportToCsv(Issues.Select(x => x.Issue), filePath);
            Autodesk.Revit.UI.TaskDialog.Show("Export", "Report exported to Desktop!");
        }

        private void ExecuteFixes(List<IssueItemViewModel> itemsToFix)
        {
            int fixedCount = 0;
            int failedCount = 0;
            int skippedCount = Issues.Count - itemsToFix.Count;
            var errorMessages = new List<string>();

            // Gom tất cả vào 1 TransactionGroup để có thể Undo bằng 1 click Ctrl+Z
            using (var tg = new TransactionGroup(_doc, "Classify Views"))
            {
                tg.Start();

                foreach (var item in itemsToFix)
                {
                    item.SyncOverrideValue();

                    using (var t = new Transaction(_doc, item.Issue.IssueType.ToString()))
                    {
                        t.Start();
                        try
                        {
                            item.Issue.FixAction.Execute(_doc);
                            t.Commit();
                            fixedCount++;
                        }
                        catch (Exception ex)
                        {
                            t.RollBack();
                            failedCount++;
                            errorMessages.Add($"View '{item.Issue.ViewName}': {ex.Message}");
                        }
                    }
                }

                tg.Assimilate(); // Gộp các transaction nhỏ lại
            }

            ResultReporter.ShowSummary(fixedCount, failedCount, skippedCount, errorMessages);
        }
    }
}