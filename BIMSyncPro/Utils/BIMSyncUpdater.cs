using System;
using Autodesk.Revit.DB;

namespace BIMSyncPro.Utils
{
    public class BIMSyncUpdater : IUpdater
    {
        private static UpdaterId _updaterId;

        public BIMSyncUpdater(AddInId addInId)
        {
            _updaterId = new UpdaterId(addInId, new Guid("A1111111-2222-3333-4444-555555555555"));
        }

        public void Execute(UpdaterData data)
        {
            Document doc = data.GetDocument();

            foreach (ElementId id in data.GetAddedElementIds())
            {
                View newView = doc.GetElement(id) as View;
                if (newView != null && !newView.IsTemplate)
                {
                    // TỰ ĐỘNG SỬA TÊN: Ép thêm tiền tố nếu chưa có
                    string currentName = newView.Name;
                    if (!currentName.StartsWith("BIM_"))
                    {
                        try { newView.Name = "BIM_" + currentName; }
                        catch { /* Xử lý nếu trùng tên */ }
                    }

                    // TỰ ĐỘNG CHUYỂN FOLDER: Dựa vào View Type
                    RevitApiUtils.SetParameterSafe(newView, "Folder_Level_1", newView.ViewType.ToString());
                }
            }
        }

        public string GetAdditionalInformation() => "Auto-corrects View names and folders.";
        public ChangePriority GetChangePriority() => ChangePriority.Views;
        public UpdaterId GetUpdaterId() => _updaterId;
        public string GetUpdaterName() => "BIMSync View Auto-Updater";
    }
}