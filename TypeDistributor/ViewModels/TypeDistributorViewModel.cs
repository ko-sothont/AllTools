using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Nice3point.Revit.Extensions;
using Nice3point.Revit.Toolkit.External;
using Nice3point.Revit.Toolkit.External.Handlers;
using TypeDistributor.Core;
using TypeDistributor.Models;

namespace TypeDistributor.ViewModels;

public partial class TypeDistributorViewModel : ObservableObject
{
    private readonly Document _doc;

    // Đổi từ danh sách Family phẳng sang danh sách Category (cấu trúc cây)
    [ObservableProperty] private ObservableCollection<CategoryItem> _categories = new();
    [ObservableProperty] private FamilyItem _selectedFamily;
    [ObservableProperty] private double _spacingX = 1500;
    [ObservableProperty] private double _spacingY = 1500;
    [ObservableProperty] private int _columns = 5;

    // Tùy chọn tự động tag
    [ObservableProperty] private bool _autoTagInstances = true;

    public TypeDistributorViewModel(Document doc)
    {
        _doc = doc;
        LoadFamilies();
    }

    private void LoadFamilies()
    {
        var allFamilies = new FilteredElementCollector(_doc)
            .OfClass(typeof(Family))
            .Cast<Family>()
            .Where(f => f.IsEditable &&
                        f.FamilyCategory != null &&
                        f.FamilyCategory.CategoryType == CategoryType.Model)
            .OrderBy(f => f.Name);

        var categoriesDict = new Dictionary<string, CategoryItem>();

        foreach (var fam in allFamilies)
        {
            var symbolIds = fam.GetFamilySymbolIds();
            if (symbolIds.Count == 0) continue;

            string catName = fam.FamilyCategory.Name;
            if (!categoriesDict.TryGetValue(catName, out var catItem))
            {
                catItem = new CategoryItem(catName);
                categoriesDict[catName] = catItem;
            }

            var familyItem = new FamilyItem(fam);
            foreach (var symbolId in symbolIds)
            {
                if (_doc.GetElement(symbolId) is FamilySymbol symbol)
                {
                    familyItem.Types.Add(new TypeItem(symbol));
                }
            }
            catItem.Families.Add(familyItem);
        }

        // Sắp xếp Category theo Alphabet và gán vào list
        Categories = new ObservableCollection<CategoryItem>(categoriesDict.Values.OrderBy(c => c.Name));
    }

    [RelayCommand]
    private void SelectAllTypes()
    {
        if (SelectedFamily == null) return;
        foreach (var type in SelectedFamily.Types) type.IsSelected = true;
    }

    [RelayCommand]
    private void DeselectAllTypes()
    {
        if (SelectedFamily == null) return;
        foreach (var type in SelectedFamily.Types) type.IsSelected = false;
    }

    [RelayCommand]
    private void PlaceInstances()
    {
        if (SelectedFamily == null) return;

        if (!SelectedFamily.Types.Any(t => t.IsSelected))
        {
            MessageBox.Show("Please select at least one type to place.", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        PlaceTypesEvent.Raise();
    }

    [ExternalEvent]
    private void PlaceTypes(UIApplication app)
    {
        var doc = app.ActiveUIDocument.Document;
        var activeView = doc.ActiveView;

        var level = activeView.GenLevel ?? new FilteredElementCollector(doc)
            .OfClass(typeof(Level))
            .Cast<Level>()
            .FirstOrDefault();

        if (level == null)
        {
            MessageBox.Show("Cannot determine the active level for placement.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        // Tag không thể đặt trong view 3D thông thường (trừ khi locked)
        bool canTag = AutoTagInstances && activeView.ViewType != ViewType.ThreeD;

        var typesToPlace = SelectedFamily.Types.Where(t => t.IsSelected).ToList();
        int successCount = 0;
        int tagFailCount = 0;

        double spX = SpacingX.FromMillimeters();
        double spY = SpacingY.FromMillimeters();
        XYZ startPt = XYZ.Zero;

        using var trans = new Transaction(doc, $"Distribute & Tag {SelectedFamily.Name}");
        trans.Start();

        var options = trans.GetFailureHandlingOptions();
        options.SetFailuresPreprocessor(new WarningDiscardPreprocessor());
        trans.SetFailureHandlingOptions(options);

        try
        {
            for (int i = 0; i < typesToPlace.Count; i++)
            {
                var typeItem = typesToPlace[i];
                if (doc.GetElement(typeItem.SymbolId) is not FamilySymbol symbol) continue;

                if (!symbol.IsActive) symbol.Activate();

                XYZ position = LayoutEngine.GetPosition(i, spX, spY, Columns, startPt);

                var instance = doc.Create.NewFamilyInstance(position, symbol, level, Autodesk.Revit.DB.Structure.StructuralType.NonStructural);
                successCount++;

                // LOGIC AUTO TAG
                // LOGIC AUTO TAG
                if (canTag)
                {
                    try
                    {
                        // 1. BẮT BUỘC CÓ: Ép Revit cập nhật hình học của đối tượng vừa rải ra
                        doc.Regenerate();

                        Reference refInstance = new Reference(instance);

                        // 2. Chỉnh khoảng cách cố định (Ví dụ chữ cách đối tượng 800mm)
                        // (Dùng 800d để C# hiểu là số thực, tránh lỗi FromMillimeters)
                        double tagDistance = 800d.FromMillimeters();
                        XYZ tagHeadPosition = position + new XYZ(0, tagDistance, 0);

                        // Tạo Tag
                        IndependentTag tag = IndependentTag.Create(
                            doc,
                            activeView.Id,
                            refInstance,
                            true, // addLeader = true
                            TagMode.TM_ADDBY_CATEGORY,
                            TagOrientation.Horizontal,
                            tagHeadPosition
                        );

                        // 3. Đổi thành Attached để đường gióng chạm vào mép hình (không đâm xuyên vào giữa)
                        tag.LeaderEndCondition = LeaderEndCondition.Attached;

                        // 4. BƯỚC QUYẾT ĐỊNH: Chốt cứng vị trí Tag Head lại!
                        // Lệnh này ép Revit không được tự động di chuyển chữ đi chỗ khác
                        tag.TagHeadPosition = tagHeadPosition;
                    }
                    catch
                    {
                        // Sẽ lỗi nếu dự án chưa load Tag cho Category đó
                        tagFailCount++;
                    }
                }
            }

            trans.Commit();

            string resultMsg = $"Thành công: Đã rải {successCount} instances.\n";
            if (canTag && tagFailCount > 0)
            {
                resultMsg += $"⚠️ Có {tagFailCount} instances không thể gắn Tag (Hãy kiểm tra xem dự án đã load Family Tag tương ứng chưa).";
            }
            else if (AutoTagInstances && !canTag)
            {
                resultMsg += "⚠️ Không thể gắn Tag vì bạn đang ở khung nhìn 3D (Hãy rải trên mặt bằng).";
            }

            MessageBox.Show(resultMsg, "Hoàn tất", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            trans.RollBack();
            MessageBox.Show($"Lỗi trong quá trình rải: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    public class WarningDiscardPreprocessor : IFailuresPreprocessor
    {
        public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
        {
            var failures = failuresAccessor.GetFailureMessages();
            foreach (var failure in failures)
            {
                if (failure.GetSeverity() == FailureSeverity.Warning)
                    failuresAccessor.DeleteWarning(failure);
            }
            return FailureProcessingResult.Continue;
        }
    }
}