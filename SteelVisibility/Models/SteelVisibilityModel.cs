using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using SteelVisibility.Core;
using System.Collections.Generic;
using System.Linq;

namespace SteelVisibility.Models
{
    public class SteelVisibilityModel
    {
        // Chạy cho toàn bộ View (Nếu không chọn gì)
        public void ApplyToAllInView(Document doc, View activeView)
        {
            var rebars = RevitFilters.GetRebars(doc, activeView);
            var concretes = RevitFilters.GetConcreteElements(doc, activeView);

            ExecuteVisibilityLogic(doc, activeView, rebars, concretes);
        }

        // Chạy cho các đối tượng được chọn trước (Pre-Selection)
        public void ApplyToPreSelection(Document doc, View activeView, ICollection<ElementId> selectedIds)
        {
            var rebars = new List<Element>();
            var concretes = new List<Element>();

            foreach (var id in selectedIds)
            {
                var elem = doc.GetElement(id);
                if (elem == null) continue;

                if (elem is Rebar rebar)
                {
                    // Nếu người dùng chọn trúng thép -> Lưu lại
                    rebars.Add(rebar);
                }
                else if (elem.Category != null)
                {
                    // Nếu người dùng chọn trúng cấu kiện khác -> Kiểm tra xem có phải bê tông không
                    var catId = (BuiltInCategory)elem.Category.Id.IntegerValue;
                    if (catId == BuiltInCategory.OST_StructuralColumns ||
                        catId == BuiltInCategory.OST_StructuralFraming ||
                        catId == BuiltInCategory.OST_StructuralFoundation ||
                        catId == BuiltInCategory.OST_Walls ||
                        catId == BuiltInCategory.OST_Floors)
                    {
                        concretes.Add(elem);

                        // QUAN TRỌNG: Lấy toàn bộ thép nằm trong cấu kiện bê tông này
                        if (RebarHostData.IsValidHost(elem))
                        {
                            var hostData = RebarHostData.GetRebarHostData(elem);
                            if (hostData != null)
                            {
                                var rebarsInHost = hostData.GetRebarsInHost();
                                foreach (var r in rebarsInHost)
                                {
                                    rebars.Add(r);
                                }
                            }
                        }
                    }
                }
            }

            // Loại bỏ các thanh thép bị trùng lặp (phòng trường hợp quét chọn cả dầm lẫn thép trong dầm)
            rebars = rebars.GroupBy(x => x.Id).Select(g => g.First()).ToList();

            ExecuteVisibilityLogic(doc, activeView, rebars, concretes);
        }

        // Hàm Core thực thi việc Ẩn/Hiện
        private void ExecuteVisibilityLogic(Document doc, View activeView, List<Element> rebars, List<Element> concretes)
        {
            if (rebars.Count == 0) return; // Nếu không có thép nào thì không làm gì cả

            using (Transaction t = new Transaction(doc, "Show Rebars Unobscured"))
            {
                t.Start();

                List<ElementId> idsToUnhide = new List<ElementId>();

                // 1. Kiểm tra Bê tông (Nếu đang bị ẩn thì bật lên)
                foreach (var c in concretes)
                {
                    if (c.IsHidden(activeView) && c.CanBeHidden(activeView))
                    {
                        idsToUnhide.Add(c.Id);
                    }
                }

                // 2. Kiểm tra Thép (Nếu đang bị ẩn thì bật lên)
                foreach (var r in rebars)
                {
                    if (r.IsHidden(activeView) && r.CanBeHidden(activeView))
                    {
                        idsToUnhide.Add(r.Id);
                    }
                }

                if (idsToUnhide.Count > 0)
                {
                    activeView.UnhideElements(idsToUnhide);
                }

                // 3. Bật xuyên thấu (Unobscured) cho thép
                foreach (var element in rebars)
                {
                    if (element is Rebar rebar)
                    {
                        rebar.SetUnobscuredInView(activeView, true);
                    }
                }

                t.Commit();
            }
        }
    }
}