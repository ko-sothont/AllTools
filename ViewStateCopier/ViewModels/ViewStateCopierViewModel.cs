using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ViewStateCopier.Models;

namespace ViewStateCopier.ViewModels
{
    public partial class ViewStateCopierViewModel : ObservableObject
    {
        private List<ViewItemModel> _allViews = new();

        [ObservableProperty]
        private ObservableCollection<ViewItemModel> _filteredViews = new();

        [ObservableProperty]
        private string _searchText = string.Empty;

        [ObservableProperty]
        private bool _selectAll;

        public string SummaryText => $"Đã chọn: {FilteredViews.Count(v => v.IsSelected)} / {FilteredViews.Count}";
        public string ActionName => "View Template, Scale, Detail Level";

        public ViewStateCopierViewModel(Document doc)
        {
            LoadViews(doc);
        }

        private void LoadViews(Document doc)
        {
            // Lấy tất cả các View trong dự án (trừ View Template và các view hệ thống không in được)
            var views = new FilteredElementCollector(doc)
                .OfClass(typeof(View))
                .Cast<View>()
                .Where(v => !v.IsTemplate && v.CanBePrinted)
                .Select(v => new ViewItemModel(v))
                .OrderBy(v => v.ViewTypeName)
                .ThenBy(v => v.ViewName)
                .ToList();

            _allViews = views;

            // Lắng nghe sự kiện click CheckBox để cập nhật số lượng "Đã chọn"
            foreach (var view in _allViews)
            {
                view.PropertyChanged += (s, e) => {
                    if (e.PropertyName == nameof(ViewItemModel.IsSelected))
                        OnPropertyChanged(nameof(SummaryText));
                };
            }
            ApplyFilter();
        }

        // Tự động chạy khi bạn gõ phím vào ô SearchBox
        partial void OnSearchTextChanged(string value) => ApplyFilter();

        // Tự động chạy khi bạn tick vào ô "Chọn tất cả"
        partial void OnSelectAllChanged(bool value)
        {
            foreach (var view in FilteredViews)
            {
                view.IsSelected = value;
            }
        }

        private void ApplyFilter()
        {
            var filtered = string.IsNullOrWhiteSpace(SearchText)
                ? _allViews
                : _allViews.Where(v => v.ViewName.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                       v.ViewTypeName.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0);

            FilteredViews = new ObservableCollection<ViewItemModel>(filtered);
            OnPropertyChanged(nameof(SummaryText));
        }

        [RelayCommand]
        private void ClearSelection()
        {
            foreach (var view in FilteredViews) view.IsSelected = false;
            SelectAll = false;
        }
    }
}