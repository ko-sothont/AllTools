using Autodesk.Revit.UI;
using BIMTreeManager.Commands;
using BIMTreeManager.Core.Events;
using BIMTreeManager.Core.Services;
using BIMTreeManager.ViewModels;
using BIMTreeManager.Views;
using Nice3point.Revit.Toolkit.External;
using System;

namespace BIMTreeManager
{
    public class Application : ExternalApplication
    {
        public static BIMTreeManagerView MainView { get; private set; }

        // Khai báo biến toàn cục
        public static BIMTreeManagerViewModel MainVM { get; private set; }

        public static readonly Guid PaneId = new Guid("98765432-1234-1234-1234-987654321000");

        public override void OnStartup()
        {
            try
            {
                // 1. Khởi tạo các Service
                var revitEventHandler = new RevitEventHandler();
                var parameterService = new ParameterService();
                var treeService = new BimTreeService(parameterService);

                // 2. Khởi tạo các ViewModel con
                var treeVM = new TreeViewModel(treeService);
                var dataGridVM = new DataGridViewModel();

                // 3. GÁN GIÁ TRỊ CHO MainVM (Đây chính là dòng bị thiếu khiến báo lỗi null)
                MainVM = new BIMTreeManagerViewModel(treeVM, dataGridVM, revitEventHandler);

                // 4. Đưa MainVM vào giao diện
                MainView = new BIMTreeManagerView(MainVM);

                // 5. Đăng ký bảng
                var dockablePaneId = new DockablePaneId(PaneId);
                this.Application.RegisterDockablePane(dockablePaneId, "BIM Tree Manager", MainView);

                // 6. Tạo nút bấm
                CreateRibbon();
            }
            catch (Exception ex)
            {
                TaskDialog.Show("Lỗi OnStartup", ex.ToString());
            }
        }

        private void CreateRibbon()
        {
            var panel = Application.CreatePanel("Commands", "BIMTreeManager");
            panel.AddPushButton<StartupCommand>("Execute")
                .SetImage("/BIMTreeManager;component/Resources/Icons/RibbonIcon16.png")
                .SetLargeImage("/BIMTreeManager;component/Resources/Icons/RibbonIcon32.png");
        }
    }
}