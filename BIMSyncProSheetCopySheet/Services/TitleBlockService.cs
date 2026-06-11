using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;

namespace BIMSyncProSheetCopy.Services
{
    public class TitleBlockService
    {
        public ElementId EnsureTitleBlock(Document sourceDoc, Document targetDoc, string familyName, string typeName)
        {
            // 1. Nếu file nguồn không có khung tên, trả về khung mặc định
            if (string.IsNullOrEmpty(familyName) || string.IsNullOrEmpty(typeName))
                return GetDefaultTitleBlock(targetDoc);

            // 2. Tìm xem file Đích đã có khung tên này chưa
            var existingTb = new FilteredElementCollector(targetDoc)
                .OfCategory(BuiltInCategory.OST_TitleBlocks)
                .OfClass(typeof(FamilySymbol))
                .Cast<FamilySymbol>()
                .FirstOrDefault(t => t.FamilyName == familyName && t.Name == typeName);

            if (existingTb != null) return existingTb.Id;

            // 3. NẾU CHƯA CÓ -> TÌM TỪ FILE NGUỒN VÀ COPY SANG
            var sourceTb = new FilteredElementCollector(sourceDoc)
                .OfCategory(BuiltInCategory.OST_TitleBlocks)
                .OfClass(typeof(FamilySymbol))
                .Cast<FamilySymbol>()
                .FirstOrDefault(t => t.FamilyName == familyName && t.Name == typeName);

            if (sourceTb != null)
            {
                CopyPasteOptions options = new CopyPasteOptions();
                var copiedIds = ElementTransformUtils.CopyElements(sourceDoc, new List<ElementId> { sourceTb.Id }, targetDoc, Transform.Identity, options);

                if (copiedIds != null && copiedIds.Count > 0)
                {
                    return copiedIds.First();
                }
            }

            // 4. Nếu lỗi không copy được, đành lấy khung tên mặc định chống cháy
            return GetDefaultTitleBlock(targetDoc);
        }

        private ElementId GetDefaultTitleBlock(Document doc)
        {
            var defaultTB = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_TitleBlocks)
                .OfClass(typeof(FamilySymbol))
                .FirstOrDefault();
            return defaultTB?.Id ?? ElementId.InvalidElementId;
        }
    }
}