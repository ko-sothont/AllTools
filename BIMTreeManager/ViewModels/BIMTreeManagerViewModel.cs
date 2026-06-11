using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq; // Thêm thư viện này để dùng hàm FirstOrDefault, Where
using System.Threading.Tasks; // Bắt buộc phải có cho Task.Run
using System.Windows.Threading;
using Autodesk.Revit.DB;      // Bắt buộc phải có cho ElementId
using Autodesk.Revit.UI;
using BIMTreeManager.Core.Events;
using BIMTreeManager.Models;
using BIMTreeManager.Views;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Runtime.InteropServices;
using ClosedXML.Excel;

namespace BIMTreeManager.ViewModels
{
    public partial class BIMTreeManagerViewModel : ViewModelBase
    {
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
        private readonly Dispatcher _uiDispatcher;
        private readonly RevitEventHandler _revitEventHandler;
        private UIApplication _uiapp;
        private List<string> _currentHierarchy = new List<string> { "Category", "Level" };

        public TreeViewModel TreeVM { get; }
        public DataGridViewModel DataGridVM { get; }

        public BIMTreeManagerViewModel(TreeViewModel treeVM, DataGridViewModel dataGridVM, RevitEventHandler revitEventHandler)
        {
            TreeVM = treeVM;
            DataGridVM = dataGridVM;
            _revitEventHandler = revitEventHandler;

            // Bắt ngay luồng UI chính lúc vừa khởi động
            _uiDispatcher = Dispatcher.CurrentDispatcher;

            TreeVM.PropertyChanged += TreeVM_PropertyChanged;

            // Lắng nghe tín hiệu Highlight từ DataGrid
            DataGridVM.OnHighlightRequested += HighlightElementsFromGrid;
        }

        public void Initialize(UIApplication uiapp)
        {
            _uiapp = uiapp;
            TreeVM.Initialize(uiapp);
        }

        [RelayCommand]
        private async Task ConfigTree()
        {
            var window = new TreeConfigurationWindow(_currentHierarchy);
            if (window.ShowDialog() == true)
            {
                _currentHierarchy = window.FinalHierarchy;
                await LoadTreeData();
            }
        }

        [RelayCommand]
        private async Task RefreshAsync()
        {
           
            string savedNodeName = TreeVM.SelectedNode?.Name;

            await LoadTreeData();

         
            if (!string.IsNullOrEmpty(savedNodeName))
            {
                var nodeToRestore = FindNodeByName(TreeVM.Nodes, savedNodeName);
                if (nodeToRestore != null)
                {
                    TreeVM.SelectedNode = nodeToRestore;
                }
            }
        }

        [RelayCommand]
        private void UpdateRevit()
        {
            if (DataGridVM.Elements == null || DataGridVM.Elements.Count == 0) return;

            // BÍ QUYẾT TẠI ĐÂY: Ép hệ điều hành Windows đánh thức Revit dậy ngay lập tức!
            try
            {
                IntPtr revitHandle = System.Diagnostics.Process.GetCurrentProcess().MainWindowHandle;
                SetForegroundWindow(revitHandle);
            }
            catch { }

            // Sau khi Revit đã tỉnh, mới bắt đầu gửi lệnh cập nhật dữ liệu xuống
            var elementsToUpdate = new List<ElementDataModel>(DataGridVM.Elements);
            if (_revitEventHandler != null)
            {
                _revitEventHandler.Raise(app => BatchEditEvent.Execute(app, elementsToUpdate));
            }
        }
        private TreeNodeModel FindNodeByName(IEnumerable<TreeNodeModel> nodes, string name)
        {
            if (nodes == null) return null;
            foreach (var node in nodes)
            {
                if (node.Name == name) return node;
                var foundInChildren = FindNodeByName(node.Children, name);
                if (foundInChildren != null) return foundInChildren;
            }
            return null;
        }
        private async Task LoadTreeData()
        {
            try
            {
                var doc = _uiapp?.ActiveUIDocument?.Document;
                if (doc == null) return;

                List<TreeNodeModel> originalNodes = await Task.Run(() =>
                {
                    return TreeVM.TreeService.BuildTree(doc, _currentHierarchy);
                });

                _uiDispatcher.Invoke(() =>
                {
                    TreeVM.Nodes.Clear();

                    if (originalNodes != null && originalNodes.Count > 0)
                    {
                        var allCategoryNode = new TreeNodeModel
                        {
                            Name = "All category",
                            Level = 0,
                            Children = new System.Collections.ObjectModel.ObservableCollection<TreeNodeModel>(originalNodes)
                        };

                        var allIds = new HashSet<ElementId>();
                        GatherAllElementIds(originalNodes, allIds);

                        allCategoryNode.ElementIds = allIds.ToList();

                        IncreaseNodeLevel(originalNodes);

                        TreeVM.Nodes.Add(allCategoryNode);
                    }
                });
            }
            catch (System.Exception ex)
            {
                Autodesk.Revit.UI.TaskDialog.Show("Lỗi Load Cây", $"Chi tiết:\n{ex.Message}\n{ex.StackTrace}");
            }
        }

        // --- 2 HÀM PHỤ TRỢ (Để ngay dưới hàm LoadTreeData) ---

        // Hàm đệ quy: Đi gom toàn bộ ElementId của các nhánh con cháu
        private void GatherAllElementIds(IEnumerable<TreeNodeModel> nodes, HashSet<ElementId> allIds)
        {
            if (nodes == null) return;
            foreach (var node in nodes)
            {
                if (node.ElementIds != null)
                {
                    foreach (var id in node.ElementIds) allIds.Add(id);
                }
                if (node.Children != null) GatherAllElementIds(node.Children, allIds);
            }
        }

        // Hàm đệ quy: Tăng cấp độ thụt lề (Level) của các nhánh bên trong lên +1
        private void IncreaseNodeLevel(IEnumerable<TreeNodeModel> nodes)
        {
            if (nodes == null) return;
            foreach (var node in nodes)
            {
                node.Level += 1;
                if (node.Children != null) IncreaseNodeLevel(node.Children);
            }
        }

        private async void TreeVM_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(TreeVM.SelectedNode))
            {
                var selectedNode = TreeVM.SelectedNode;
                var doc = _uiapp?.ActiveUIDocument?.Document;

                if (selectedNode != null && selectedNode.ElementIds.Count > 0 && doc != null)
                {
                    await DataGridVM.LoadDataForNodeAsync(doc, selectedNode);

                    _revitEventHandler.Raise(app =>
                        SelectElementEvent.Execute(app, selectedNode.ElementIds, zoom: true, isolate: false)
                    );
                }
                else
                {
                    DataGridVM.Elements.Clear();
                }
            }
        }

        // ĐÂY LÀ PHẦN QUAN TRỌNG NHẤT VỪA ĐƯỢC NÂNG CẤP
        public void HighlightElementsFromGrid(List<ElementId> elementIds)
        {
            if (_revitEventHandler == null)
            {
                System.Windows.MessageBox.Show("Lỗi: _revitEventHandler bị NULL!", "Debug");
                return;
            }

            _revitEventHandler.Raise(app =>
            {
                try
                {
                    var uidoc = app.ActiveUIDocument;
                    if (uidoc != null && elementIds.Count > 0)
                    {
                        // 1. Ép Revit chọn đối tượng
                        uidoc.Selection.SetElementIds(elementIds);

                        // 2. Ép Revit phải tải lại giao diện (Bảng Properties sẽ nhảy số theo)
                        uidoc.RefreshActiveView();
                    }
                }
                catch (System.Exception ex)
                {
                    Autodesk.Revit.UI.TaskDialog.Show("Lỗi Revit API", ex.Message);
                }
            });
        }

        // ==============================================================================
        // PHẦN CODE CHÈN THÊM: XUẤT EXCEL (.xlsx) VÀ XUẤT DRAFTING VIEW (GIỮ NGUYÊN BỘ CŨ)
        // ==============================================================================
        [RelayCommand]
        private async Task ExportExcelAsync()
        {
            if (DataGridVM.Elements == null || DataGridVM.Elements.Count == 0)
            {
                System.Windows.MessageBox.Show("Bảng đang trống, không có dữ liệu để xuất!", "Thông báo");
                return;
            }

            string currentCategory = DataGridVM.Elements.First().CategoryName;

            var saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Excel Workbook (*.xlsx)|*.xlsx",
                FileName = $"Bao_Cao_{currentCategory}.xlsx",
                RestoreDirectory = true
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                string filePath = saveFileDialog.FileName;
                var elementsToExport = DataGridVM.Elements.ToList();

                // Chạy ngầm để giải phóng luồng giao diện WPF
                await Task.Run(() =>
                {
                    try
                    {
                        // SỬ DỤNG CLOSEDXML THAY CHO EPPLUS
                        using (var workbook = new XLWorkbook())
                        {
                            // Tên Sheet trong Excel tối đa 31 ký tự, ta cắt chuỗi để đề phòng lỗi
                            string sheetName = currentCategory.Length > 31 ? currentCategory.Substring(0, 31) : currentCategory;
                            var ws = workbook.Worksheets.Add(sheetName);

                            // 1. TẠO DANH SÁCH TIÊU ĐỀ CỘT
                            var headers = new List<string> { "Element ID", "Category", "Family", "Tên (Element Name)" };

                            var firstItem = elementsToExport.FirstOrDefault();
                            if (firstItem != null && firstItem.DynamicParameters != null)
                            {
                                foreach (var key in firstItem.DynamicParameters.Keys)
                                {
                                    headers.Add(key);
                                }
                            }

                            // 2. GHI TIÊU ĐỀ VÀ TRANG TRÍ (CÚ PHÁP CLOSEDXML)
                            for (int i = 0; i < headers.Count; i++)
                            {
                                ws.Cell(1, i + 1).Value = headers[i];
                            }

                            var headerRange = ws.Range(1, 1, 1, headers.Count);
                            headerRange.Style.Font.Bold = true;
                            headerRange.Style.Fill.BackgroundColor = XLColor.FromArgb(0, 80, 136); // Màu Primary Blue
                            headerRange.Style.Font.FontColor = XLColor.White;
                            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                            // 3. TRÚT TOÀN BỘ DỮ LIỆU TỪ BẢNG XUỐNG EXCEL
                            int currentRow = 2;
                            foreach (var item in elementsToExport)
                            {
                                ws.Cell(currentRow, 1).Value = item.Id.IntegerValue;
                                ws.Cell(currentRow, 2).Value = item.CategoryName ?? "";
                                ws.Cell(currentRow, 3).Value = item.FamilyName ?? "";
                                ws.Cell(currentRow, 4).Value = item.ElementName ?? "";

                                int currentCol = 5;
                                foreach (var header in headers.Skip(4))
                                {
                                    string val = item.DynamicParameters.ContainsKey(header) ? item.DynamicParameters[header]?.ToString() : "";
                                    ws.Cell(currentRow, currentCol).Value = val;
                                    currentCol++;
                                }

                                currentRow++;
                            }

                            // Tự động căn chỉnh độ rộng các cột cho đẹp
                            ws.Columns().AdjustToContents();

                            // 4. LƯU FILE
                            workbook.SaveAs(filePath);
                        }

                        // Mở file Excel lên cho người dùng xem luôn
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(filePath) { UseShellExecute = true });
                    }
                    catch (System.Exception ex)
                    {
                        System.Windows.Application.Current.Dispatcher.Invoke(() =>
                        {
                            System.Windows.MessageBox.Show("Lỗi xuất Excel: Đảm bảo bạn đã tắt file Excel đó nếu đang mở.\nChi tiết: " + ex.Message, "Lỗi");
                        });
                    }
                });

                // Ép hệ điều hành Windows kích hoạt luồng sự kiện ngầm của Revit tỉnh giấc ngay lập tức!
                try
                {
                    IntPtr revitHandle = System.Diagnostics.Process.GetCurrentProcess().MainWindowHandle;
                    SetForegroundWindow(revitHandle);
                }
                catch { }
            }
        }

        // HÀM ĐỆ QUY: Ghi Node, tự động thụt lề và in danh sách Element nếu là lá
        private void WriteNodeToExcel(IXLWorksheet ws, BIMTreeManager.Models.TreeNodeModel node, ref int row)
        {
            // Ghi tên Node và Số lượng
            ws.Cell(row, 1).Value = node.Name;
            ws.Cell(row, 2).Value = node.Count;

            // TÍNH NĂNG XỊN: Thụt lề (Indent) chuẩn theo cấp độ của Node
            ws.Cell(row, 1).Style.Alignment.Indent = node.Level;

            var range = ws.Range(row, 1, row, 2);
            range.Style.Font.Bold = true;
            range.Style.Fill.PatternType = XLFillPatternValues.Solid;
            range.Style.Fill.BackgroundColor = XLColor.FromArgb(241, 245, 249); // Màu xám nhạt

            row++;

            // Nếu Node này có con, tiếp tục đệ quy
            if (node.Children != null && node.Children.Count > 0)
            {
                foreach (var child in node.Children)
                {
                    WriteNodeToExcel(ws, child, ref row);
                }
            }
            else
            {
                // NẾU LÀ NODE LÁ (Không còn con): Lấy danh sách ID xuất ra thành các dòng chi tiết
                if (node.ElementIds != null && node.ElementIds.Count > 0)
                {
                    // Trích xuất dữ liệu từ DataGridVM (nếu có sẵn) hoặc lấy thô
                    var elementsInNode = DataGridVM.Elements.Where(e => node.ElementIds.Contains(e.Id)).ToList();

                    foreach (var el in elementsInNode)
                    {
                        ws.Cell(row, 1).Value = el.ElementName;
                        ws.Cell(row, 1).Style.Alignment.Indent = node.Level + 1; // Thụt lề sâu hơn Node cha 1 cấp
                        ws.Cell(row, 1).Style.Font.Italic = true;

                        ws.Cell(row, 3).Value = el.Id.IntegerValue;
                        ws.Cell(row, 4).Value = el.CategoryName;
                        row++;
                    }
                }
            }
        }
        [RelayCommand]
        private void ExportToDraftingView()
        {
            if (TreeVM.Nodes == null || TreeVM.Nodes.Count == 0) return;

            if (_revitEventHandler != null)
            {
                _revitEventHandler.Raise(app =>
                {
                    Document doc = app.ActiveUIDocument.Document;

                    using (Transaction t = new Transaction(doc, "Tạo Drafting View Report"))
                    {
                        t.Start();

                        // 1. TÌM LOẠI VIEW DRAFTING
                        ViewFamilyType draftingFamily = new FilteredElementCollector(doc)
                            .OfClass(typeof(ViewFamilyType))
                            .Cast<ViewFamilyType>()
                            .FirstOrDefault(x => x.ViewFamily == ViewFamily.Drafting);

                        if (draftingFamily == null)
                        {
                            TaskDialog.Show("Lỗi", "Không tìm thấy View Family Type cho Drafting View trong dự án này!");
                            return;
                        }

                        // 2. TẠO DRAFTING VIEW MỚI
                        ViewDrafting reportView = ViewDrafting.Create(doc, draftingFamily.Id);
                        reportView.Name = "BIM Tree Report - " + System.DateTime.Now.ToString("HH:mm:ss");

                        // 3. TÌM TEXT NOTE TYPE MẶC ĐỊNH
                        TextNoteType textType = new FilteredElementCollector(doc)
                            .OfClass(typeof(TextNoteType))
                            .Cast<TextNoteType>()
                            .FirstOrDefault();

                        // 4. XÂY DỰNG NỘI DUNG VĂN BẢN (Có thụt lề bằng dấu cách)
                        System.Text.StringBuilder sb = new System.Text.StringBuilder();
                        sb.AppendLine("BÁO CÁO CẤU TRÚC MÔ HÌNH (BIM TREE)");
                        sb.AppendLine("==================================");

                        foreach (var node in TreeVM.Nodes)
                        {
                            BuildTextHierarchy(node, sb);
                        }

                        // 5. ĐẶT TEXT VÀO BẢN VẼ TẠI TỌA ĐỘ (0,0,0)
                        XYZ insertionPoint = XYZ.Zero;
                        TextNoteOptions options = new TextNoteOptions(textType.Id)
                        {
                            HorizontalAlignment = HorizontalTextAlignment.Left,
                            TypeId = textType.Id
                        };

                        TextNote textNote = TextNote.Create(doc, reportView.Id, insertionPoint, sb.ToString(), options);

                        t.Commit();

                        // Ép Revit tự động mở View vừa tạo lên màn hình cho bạn xem luôn!
                        app.ActiveUIDocument.ActiveView = reportView;
                    }
                });
            }
        }

        // Hàm đệ quy tạo chuỗi Text thụt lề
        private void BuildTextHierarchy(BIMTreeManager.Models.TreeNodeModel node, System.Text.StringBuilder sb)
        {
            // Tạo dấu thụt lề: Mỗi level là 4 khoảng trắng
            string indent = new string(' ', node.Level * 4);

            sb.AppendLine($"{indent}├─ {node.Name} (Số lượng: {node.Count})");

            if (node.Children != null && node.Children.Count > 0)
            {
                foreach (var child in node.Children)
                {
                    BuildTextHierarchy(child, sb);
                }
            }
        }
    }
}