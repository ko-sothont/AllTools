using Autodesk.Revit.UI;
using BIMTreeManager.Core.Services;
using BIMTreeManager.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace BIMTreeManager.ViewModels
{
    public partial class TreeViewModel : ViewModelBase
    {
        private readonly BimTreeService _treeService;
        private UIApplication _uiapp;
        public BimTreeService TreeService { get; }
        [ObservableProperty]
        private ObservableCollection<TreeNodeModel> _nodes = new ObservableCollection<TreeNodeModel>();

        [ObservableProperty]
        private TreeNodeModel _selectedNode;

        public TreeViewModel(BimTreeService treeService)
        {
            // Gán dữ liệu vào thuộc tính public
            TreeService = treeService;
        }
        // Nhận context của Revit từ View chính khi mở Pane
        public void Initialize(UIApplication uiapp)
        {
            _uiapp = uiapp;
        }

        /// <summary>
        /// Command chạy bất đồng bộ để xây dựng cây mà không treo giao diện Revit (NFR-1, NFR-2)
        /// </summary>
        [RelayCommand]
        private async Task BuildTreeAsync(List<string> hierarchyParameters)
        {
            var doc = _uiapp?.ActiveUIDocument?.Document;
            if (doc == null || hierarchyParameters == null) return;

            // Chuyển tác vụ xử lý data nặng xuống Background Thread
            var resultNodes = await Task.Run(() => _treeService.BuildTree(doc, hierarchyParameters));

            // Cập nhật lên UI Thread
            Nodes.Clear();
            foreach (var node in resultNodes)
            {
                Nodes.Add(node);
            }
        }
    }
}