using Autodesk.Revit.DB;
using BIMTreeManager.Models;
using BIMTreeManager.Views;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace BIMTreeManager.ViewModels
{
    public partial class DataGridViewModel : ViewModelBase
    {
        public event Action<string, string, bool> OnRequestAddColumn;
        public event Action OnResetColumns;
        public event Action<string> OnRequestRemoveColumn;
        public event Action<List<ElementId>> OnHighlightRequested;

        // BỘ NHỚ THÔNG MINH: Nhớ cột theo từng Category riêng biệt
        private Dictionary<string, List<string>> _categoryColumnsTracker = new Dictionary<string, List<string>>();
        private List<string> _currentActiveColumns = new List<string>();
        private string _currentCategoryKey = "Default";

        private Document _currentDoc;
        private List<ElementDataModel> _allElements = new List<ElementDataModel>();

        [ObservableProperty]
        private ObservableCollection<ElementDataModel> _elements = new ObservableCollection<ElementDataModel>();

        [ObservableProperty]
        private string _searchKeyword;

        partial void OnSearchKeywordChanged(string value) => ApplyFilter();

        public void RequestHighlight(List<ElementId> ids)
        {
            OnHighlightRequested?.Invoke(ids);
        }
        private bool IsParameterReadOnly(string paramName)
        {
            if (_currentDoc == null || _allElements.Count == 0) return true;
            var el = _currentDoc.GetElement(_allElements.First().Id);

            // 4 cột mặc định luôn luôn là ReadOnly
            if (paramName == "Element ID" || paramName == "Category" || paramName == "Family" || paramName == "Tên (Element Name)") return true;

            Parameter p = el.LookupParameter(paramName);
            if (p == null)
            {
                var type = _currentDoc.GetElement(el.GetTypeId()) as ElementType;
                p = type?.LookupParameter(paramName);
            }
            return p?.IsReadOnly ?? true;
        }
        public async Task LoadDataForNodeAsync(Document doc, TreeNodeModel selectedNode)
        {
            // BƯỚC 1: Xóa sạch cột cũ trên giao diện
            OnResetColumns?.Invoke();

            if (doc == null || selectedNode == null || selectedNode.ElementIds.Count == 0)
            {
                ClearData();
                return;
            }

            _currentDoc = doc;

            var dataList = await Task.Run(() =>
            {
                var list = new List<ElementDataModel>();
                foreach (var id in selectedNode.ElementIds)
                {
                    var el = doc.GetElement(id);
                    if (el != null)
                    {
                        string familyName = "Unknown";
                        if (el is FamilyInstance fi && fi.Symbol != null) familyName = fi.Symbol.FamilyName;
                        else
                        {
                            var type = doc.GetElement(el.GetTypeId()) as ElementType;
                            familyName = type?.FamilyName ?? el.Category?.Name ?? "Unknown";
                        }

                        list.Add(new ElementDataModel
                        {
                            Id = id,
                            ElementName = el.Name,
                            CategoryName = el.Category?.Name ?? "Unknown",
                            FamilyName = familyName
                        });
                    }
                }
                return list;
            });

            _allElements = dataList;

            // BƯỚC 2: TÌM CUỐN SỔ TAY CỦA CATEGORY HIỆN TẠI
            _currentCategoryKey = _allElements.FirstOrDefault()?.CategoryName ?? "Unknown";

            if (!_categoryColumnsTracker.ContainsKey(_currentCategoryKey))
            {
                // Trả lại sự trong sáng: Mới mở lên không tự động add thêm cột động nào cả!
                _categoryColumnsTracker[_currentCategoryKey] = new List<string>();
            }
            // Trỏ danh sách cột hiện tại vào đúng cuốn sổ của Category này
            _currentActiveColumns = _categoryColumnsTracker[_currentCategoryKey];

            // BƯỚC 3: Điền dữ liệu cho các cột đã lưu của Category này
            foreach (var item in _allElements)
            {
                var el = doc.GetElement(item.Id);
                foreach (var colName in _currentActiveColumns)
                {
                    string val = GetParamValueAsString(el, colName);
                    item.SetParameterValue(colName, val);
                }
            }

            SearchKeyword = string.Empty;
            ApplyFilter();

            // BƯỚC 4: Vẽ lại cột lên WPF
            foreach (var col in _currentActiveColumns)
            {
                bool isReadOnly = IsParameterReadOnly(col);
                OnRequestAddColumn?.Invoke(col, col, isReadOnly);
            }
        }

        [RelayCommand]
        private void AddParameter()
        {
            if (_currentDoc == null || _allElements.Count == 0) return;

            var firstEl = _currentDoc.GetElement(_allElements.First().Id);

            // [THÊM 1]: Thay HashSet thành Dictionary để nhớ thêm trạng thái ReadOnly
            var availableParams = new Dictionary<string, bool>();

            foreach (Parameter p in firstEl.Parameters)
                availableParams[p.Definition.Name] = p.IsReadOnly;

            var type = _currentDoc.GetElement(firstEl.GetTypeId()) as ElementType;
            if (type != null)
                foreach (Parameter p in type.Parameters)
                    availableParams[p.Definition.Name] = p.IsReadOnly;

            // NHÉT TAY 4 CỘT MẶC ĐỊNH VÀO DANH SÁCH ĐỂ NÓ HIỆN LÊN BẢNG CHỌN (Mặc định khóa)
            availableParams["Element ID"] = true;
            availableParams["Category"] = true;
            availableParams["Family"] = true;
            availableParams["Tên (Element Name)"] = true;

            // [THÊM 2]: Truyền Dictionary vào cửa sổ (Cửa sổ đã được set logic tự động sắp xếp Alphabet ở Bước 1)
            var window = new ParameterSelectionWindow(availableParams, _currentActiveColumns);
            if (window.ShowDialog() == true)
            {
                var newSelection = window.FinalSelectedParams;

                var columnsToRemove = _currentActiveColumns.Except(newSelection).ToList();
                foreach (var col in columnsToRemove)
                {
                    OnRequestRemoveColumn?.Invoke(col);
                    _currentActiveColumns.Remove(col);
                }

                var columnsToAdd = newSelection.Except(_currentActiveColumns).ToList();
                foreach (var col in columnsToAdd)
                {
                    foreach (var item in _allElements)
                    {
                        var el = _currentDoc.GetElement(item.Id);
                        string val = GetParamValueAsString(el, col);
                        item.SetParameterValue(col, val);
                    }

                    // [THÊM 3]: Tra cứu xem cột này có bị ReadOnly không để ra lệnh cho bảng WPF khóa lại
                    bool isReadOnly = availableParams.ContainsKey(col) ? availableParams[col] : true;
                    OnRequestAddColumn?.Invoke(col, col, isReadOnly);

                    _currentActiveColumns.Add(col);
                }
            }
        }

        private string GetParamValueAsString(Element el, string paramName)
        {
            if (el == null) return "";
            Parameter p = el.LookupParameter(paramName);
            if (p == null)
            {
                var type = _currentDoc.GetElement(el.GetTypeId()) as ElementType;
                p = type?.LookupParameter(paramName);
            }

            if (p == null || !p.HasValue) return "";

            switch (p.StorageType)
            {
                case StorageType.String:
                    return p.AsString();
                case StorageType.Integer:
                    string intValStr = p.AsValueString();
                    return !string.IsNullOrEmpty(intValStr) ? intValStr : p.AsInteger().ToString();
                case StorageType.ElementId:
                    var targetEl = _currentDoc.GetElement(p.AsElementId());
                    return targetEl?.Name ?? "";

                case StorageType.Double:
                    string valStr = p.AsValueString();

                    // Kiểm tra nếu chuỗi chỉ toàn số (không có chữ cái, m², m³...) thì mới ép thêm đơn vị
                    if (!string.IsNullOrEmpty(valStr) && !valStr.Any(c => char.IsLetter(c) || c == '²' || c == '³' || c == '°' || c == '%'))
                    {
                        try
                        {
                            Autodesk.Revit.DB.ForgeTypeId specTypeId = p.Definition.GetDataType();
                            Autodesk.Revit.DB.FormatOptions fo = _currentDoc.GetUnits().GetFormatOptions(specTypeId);
                            Autodesk.Revit.DB.ForgeTypeId unitTypeId = fo.GetUnitTypeId();

                            if (unitTypeId != null && !unitTypeId.Empty())
                            {
                                string shortSymbol = "";

                                // 3. Lấy danh sách các ký hiệu viết tắt hợp lệ của đơn vị này
                                var validSymbols = Autodesk.Revit.DB.FormatOptions.GetValidSymbols(unitTypeId);

                                if (validSymbols != null)
                                {
                                    foreach (var symId in validSymbols)
                                    {
                                        if (symId != null && !symId.Empty())
                                        {
                                            string tempLabel = Autodesk.Revit.DB.LabelUtils.GetLabelForSymbol(symId);
                                            // Bỏ qua các nhãn rỗng hoặc "None", lấy nhãn viết tắt đầu tiên (VD: mm)
                                            if (!string.IsNullOrWhiteSpace(tempLabel) && tempLabel != "None")
                                            {
                                                shortSymbol = tempLabel;
                                                break;
                                            }
                                        }
                                    }
                                }

                                // Nếu không tìm được ký hiệu viết tắt, mới phải dùng tên đầy đủ dự phòng
                                if (string.IsNullOrWhiteSpace(shortSymbol))
                                {
                                    shortSymbol = Autodesk.Revit.DB.LabelUtils.GetLabelForUnit(unitTypeId);
                                }

                                if (!string.IsNullOrWhiteSpace(shortSymbol) && shortSymbol != "General")
                                {
                                    return $"{valStr} {shortSymbol}";
                                }
                            }
                        }
                        catch { } // An toàn bỏ qua nếu gặp lỗi
                    }
                    return !string.IsNullOrEmpty(valStr) ? valStr : p.AsDouble().ToString();

                default:
                    return p.AsValueString();
            }
        }
        private void ApplyFilter()
        {
            Elements.Clear();
            if (string.IsNullOrWhiteSpace(SearchKeyword))
            {
                foreach (var item in _allElements) Elements.Add(item);
                return;
            }

            string keyword = SearchKeyword.ToLower();
            var filteredList = _allElements.Where(e =>
                (e.ElementName != null && e.ElementName.ToLower().Contains(keyword)) ||
                (e.CategoryName != null && e.CategoryName.ToLower().Contains(keyword)) ||
                (e.FamilyName != null && e.FamilyName.ToLower().Contains(keyword)) ||
                e.Id.IntegerValue.ToString().Contains(keyword)
            ).ToList();

            foreach (var item in filteredList) Elements.Add(item);
        }

        private void ClearData()
        {
            _allElements.Clear();
            Elements.Clear();
            SearchKeyword = string.Empty;
        }
    }
}