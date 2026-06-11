using System.Reflection; // Bổ sung thư viện này để lấy đường dẫn Add-in
using Autodesk.Revit.UI;
using Autodesk.Revit.DB;
using Nice3point.Revit.Toolkit.External;
using BIMSyncPro.Commands;
using BIMSyncPro.Utils;

namespace BIMSyncPro
{
    public class Application : ExternalApplication
    {
        public override void OnStartup()
        {
            // 1. TẠO THANH CÔNG CỤ (RIBBON) BẰNG REVIT API CHUẨN
            string tabName = "BIMSync Pro";
            string panelName = "Main Tools";

            Application.CreateRibbonTab(tabName);
            var panel = Application.CreateRibbonPanel(tabName, panelName);

            // Lấy đường dẫn file dll của Add-in hiện tại
            string assemblyPath = Assembly.GetExecutingAssembly().Location;

            // --- TẠO NÚT 1: MAIN DASHBOARD ---
            PushButtonData mainBtnData = new PushButtonData(
                "StartupCommandBtn", // Tên định danh (không được trùng)
                "Mở\nBIMSync",       // Tên hiển thị trên nút
                assemblyPath,        // Đường dẫn file dll
                typeof(StartupCommand).FullName // Class sẽ được gọi khi bấm nút
            );
            var mainBtn = panel.AddItem(mainBtnData) as PushButton;
            mainBtn.ToolTip = "Bảng điều khiển quản lý View, Sheet & Parameters";

            // --- TẠO NÚT 2: SYNC LEGEND ---
            PushButtonData legendBtnData = new PushButtonData(
                "SyncLegendCommandBtn",
                "Sync\nLegend",
                assemblyPath,
                typeof(SyncLegendCommand).FullName
            );
            var legendBtn = panel.AddItem(legendBtnData) as PushButton;
            legendBtn.ToolTip = "Copy Legend giữ nguyên tọa độ";

            // 2. ĐĂNG KÝ CÁC BOT CHẠY NGẦM (IUPDATER)
            RegisterUpdaters();
        }

        private void RegisterUpdaters()
        {
            // Bot 1: Tự động sửa lỗi tên và folder cho View mới tạo
            BIMSyncUpdater viewUpdater = new BIMSyncUpdater(Application.ActiveAddInId);
            UpdaterRegistry.RegisterUpdater(viewUpdater);
            ElementCategoryFilter viewFilter = new ElementCategoryFilter(BuiltInCategory.OST_Views);
            UpdaterRegistry.AddTrigger(viewUpdater.GetUpdaterId(), viewFilter, Element.GetChangeTypeElementAddition());

            // Bot 2: Tự động cập nhật STT Sheet khi có sự thay đổi
            SheetNumberUpdater sheetUpdater = new SheetNumberUpdater(Application.ActiveAddInId);
            UpdaterRegistry.RegisterUpdater(sheetUpdater);
            ElementCategoryFilter sheetFilter = new ElementCategoryFilter(BuiltInCategory.OST_Sheets);
            UpdaterRegistry.AddTrigger(sheetUpdater.GetUpdaterId(), sheetFilter, Element.GetChangeTypeElementDeletion());
        }

        public override void OnShutdown()
        {
            // Hủy đăng ký để dọn dẹp bộ nhớ
            UpdaterRegistry.UnregisterUpdater(new BIMSyncUpdater(Application.ActiveAddInId).GetUpdaterId());
            UpdaterRegistry.UnregisterUpdater(new SheetNumberUpdater(Application.ActiveAddInId).GetUpdaterId());
        }
    }
}