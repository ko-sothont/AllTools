using System;
using System.Linq;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Nice3point.Revit.Toolkit.External;
using ViewStateCopier.ViewModels;
using ViewStateCopier.Views;

namespace ViewStateCopier.Commands
{
    [Transaction(TransactionMode.Manual)]
    public class StartupCommand : ExternalCommand
    {
        public override void Execute()
        {
            // Các thuộc tính có sẵn từ Nice3point
            Document doc = Document;
            View activeView = doc.ActiveView;

            // Khởi tạo MVVM
            var viewModel = new ViewStateCopierViewModel(doc);
            var view = new ViewStateCopierView(viewModel);

            // Hiện giao diện lên
            if (view.ShowDialog() == true)
            {
                // Lọc ra các View mà người dùng đã tick chọn
                var selectedViews = viewModel.FilteredViews
                    .Where(v => v.IsSelected)
                    .Select(v => v.RevitView)
                    .ToList();

                if (!selectedViews.Any()) return;

                // Bắt đầu Transaction thay đổi dữ liệu Revit
                using (Transaction t = new Transaction(doc, "Paste View State"))
                {
                    t.Start();

                    int successCount = 0;

                    foreach (var targetView in selectedViews)
                    {
                        // Không paste vào chính nó
                        if (targetView.Id == activeView.Id) continue;

                        try
                        {
                            // 1. Nếu View nguồn có View Template, thì gán luôn Template
                            if (activeView.ViewTemplateId != ElementId.InvalidElementId)
                            {
                                targetView.ViewTemplateId = activeView.ViewTemplateId;
                            }
                            else
                            {
                                // 2. Nếu không có Template, copy các thông số hiển thị cơ bản
                                targetView.Scale = activeView.Scale;
                                targetView.DetailLevel = activeView.DetailLevel;
                                targetView.DisplayStyle = activeView.DisplayStyle;
                            }
                            successCount++;
                        }
                        catch
                        {
                            // Try-catch đề phòng một số View hệ thống không cho đổi Tỷ lệ
                        }
                    }

                    t.Commit();
                    TaskDialog.Show("Thành công", $"Đã dán thuộc tính từ [{activeView.Name}] sang {successCount} views khác.");
                }
            }
        }
    }
}