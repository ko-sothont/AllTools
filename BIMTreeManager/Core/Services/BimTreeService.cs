using Autodesk.Revit.DB;
using BIMTreeManager.Models;
using System.Collections.Generic;
using System.Linq;

namespace BIMTreeManager.Core.Services
{
    public class BimTreeService
    {
        private readonly ParameterService _parameterService;

        public BimTreeService(ParameterService parameterService)
        {
            _parameterService = parameterService;
        }

        public List<TreeNodeModel> BuildTree(Document doc, List<string> hierarchyParameters)
        {
            if (hierarchyParameters == null || !hierarchyParameters.Any())
                return new List<TreeNodeModel>();

            // 1. Lấy toàn bộ element mô hình (Chuyển sang List để dễ nhét thêm đồ vào)
            var elements = RevitApi.GetModelElements(doc).ToList();

            // ====================================================
            // TÍNH NĂNG MỚI: NHẶT THÊM SHEETS VÀ SCHEDULES
            // ====================================================

            // Lấy toàn bộ Sheets (Bản vẽ)
            var sheets = new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSheet))
                .WhereElementIsNotElementType()
                .ToElements();
            elements.AddRange(sheets);

            // Lấy toàn bộ Schedules (Bảng thống kê)
            // Kèm tính năng thông minh: Lọc bỏ các bảng rác ẩn của Revit (như Revision Schedule)
            var schedules = new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSchedule))
                .WhereElementIsNotElementType()
                .Cast<ViewSchedule>()
                .Where(s => !s.IsInternalKeynoteSchedule && !s.IsTitleblockRevisionSchedule)
                .Cast<Element>()
                .ToList();
            elements.AddRange(schedules);

            // ====================================================

            // 2. Bắt đầu đệ quy để gom nhóm
            return GroupElementsByHierarchy(elements, hierarchyParameters, 0, "Root");
        }

        private List<TreeNodeModel> GroupElementsByHierarchy(
            IEnumerable<Element> elements,
            List<string> hierarchy,
            int currentLevelIndex,
            string parentPath)
        {
            var nodes = new List<TreeNodeModel>();

            if (currentLevelIndex >= hierarchy.Count)
            {
                return nodes;
            }

            string currentParameter = hierarchy[currentLevelIndex];

            var groupedElements = elements
                .GroupBy(e => _parameterService.GetParameterValueForGrouping(e, currentParameter))
                .OrderBy(g => g.Key);

            foreach (var group in groupedElements)
            {
                string nodeName = group.Key;
                var elementsInGroup = group.ToList();

                var node = new TreeNodeModel
                {
                    Name = nodeName,
                    Level = currentLevelIndex,
                    Path = $"{parentPath}\\{nodeName}",
                    ParameterName = currentParameter,
                    ElementIds = elementsInGroup.Select(e => e.Id).ToList(),
                    IsExpanded = false
                };

                var children = GroupElementsByHierarchy(elementsInGroup, hierarchy, currentLevelIndex + 1, node.Path);

                foreach (var child in children)
                {
                    node.Children.Add(child);
                }

                nodes.Add(node);
            }

            return nodes;
        }
    }
}