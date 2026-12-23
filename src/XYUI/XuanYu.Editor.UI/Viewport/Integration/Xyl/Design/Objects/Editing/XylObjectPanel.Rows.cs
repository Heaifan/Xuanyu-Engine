using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel
{
    private void RenderRows()
    {
        _rendering = true;
        try
        {
            _commitField = null; _fieldPending = null; _rows.Children.Clear(); _rowViews.Clear(); _objectHeader.Children.Clear();
            string search = _search.Text ?? "";
            RefreshAssetSummary();
            foreach (var obj in _objects.Objects.Where(o => o.Id == _selected))
            {
                ObjectRow(obj);
                if (Bound(obj.Id)) { RenderBoundRows(obj.Id); continue; }
                bool match = obj.Name.Contains(search, StringComparison.OrdinalIgnoreCase);
                var properties = obj.Properties.Where(p => match || p.Name.Contains(search, StringComparison.OrdinalIgnoreCase)).ToArray();
                if (!match && properties.Length == 0) continue;
                for (int i = 0; i < properties.Length; i++) PropertyRow(obj.Id, properties[i]);
            }
            _empty.IsVisible = _selected is null || _rows.Children.Count == 0; _empty.Content = _empty.IsVisible ? (_selected is null ? EmptyObjects(search) : Caption(search.Length > 0 ? "没有匹配属性" : "暂无属性 · 使用上方添加属性")) : null;
            PaintRows(); }
        finally { _rendering = false; }
    }
    private void ObjectRow(XylExperimentObject obj)
    {
        var grid = new Grid { ColumnDefinitions = new("*,Auto,Auto"), ColumnSpacing = 8 }; var name = new Grid { ColumnDefinitions = new("0,24,*") };
        Cell(name, LeftSvgIcon.Create("Types/xyl-object", 14), 1);
        var field = Field(obj.Id, null, "name", () => _objects.Get(obj.Id).Name, text => _objects.Rename(obj.Id, text), true);
        field.IsReadOnly = Bound(obj.Id);
        field.FontSize = 18; field.Foreground = EditorTheme.TextMain; Cell(name, field, 2);
        Cell(grid, name, 0); Cell(grid, Caption($"{obj.Properties.Count} 项"), 1);
        Cell(grid, Caption(Bound(obj.Id) ? "XYS 绑定" : "独立对象"), 2);
        _objectHeader.Children.Add(new Border { Child = grid, Padding = new Thickness(8), Background = EditorTheme.PanelBg, ContextMenu = ObjectMenu(obj.Id, null) });
    }
    private void PropertyRow(Guid id, XylExperimentProperty property)
    {
        Guid key = property.Id; XylExperimentProperty Current() => _objects.GetProperty(id, key);
        var grid = Cells();
        Cell(grid, Caption(property.Name), 0); var value = Field(id, key, "value", () => XylEditRow.FormatValue(Current().Value), text => _objects.SetValue(id, key, text));
        Cell(grid, value, 1); Cell(grid, Field(id, key, "unit", () => Current().Unit, text => _objects.EditProperty(id, key, p => p with { Unit = text })), 2);
        Cell(grid, Caption(property.Value.IsBoolean ? "boolean" : "float64"), 3); Append(grid, id, key);
    }
    private void Append(Grid grid, Guid id, Guid? property)
    {
        var row = new Border { Child = grid, MinHeight = 28, BorderBrush = XylExperimentPalette.GridLine,
            BorderThickness = new Thickness(2, 0, 0, 1) };
        row.AddHandler(PointerPressedEvent, (_, _) => Select(id, property), RoutingStrategies.Tunnel);
        // 子控件已选择具体字段时，父行不得再覆盖源码定位。
        row.AddHandler(GotFocusEvent, (_, _) =>
        { if (_selected != id || _property != property) Select(id, property); }, RoutingStrategies.Bubble);
        row.ContextMenu = ObjectMenu(id, property); _rowViews.Add((row, id, property)); _rows.Children.Add(row);
    }
    private void PaintRows()
    {
        int index = 0; foreach (var item in _rowViews)
        {
            bool selected = item.Id == _selected && item.Property == _property;
            bool alternate = item.Property is not null && index++ % 2 != 0;
            item.Row.Background = selected ? EditorTheme.AccentSoft : item.Property is null ? XylExperimentPalette.Object.Header :
                alternate ? XylExperimentPalette.Zebra : EditorTheme.PanelBg;
            item.Row.BorderBrush = selected ? XylExperimentPalette.Object.Accent : XylExperimentPalette.GridLine;
        }
    }
    private void Select(Guid id, Guid? property, string field = "id")
    {
        if (_rendering) return;
        if (_selected == id && _property == property) { LocateObjectSource(field); return; }
        if (!_sourceDraft) _commitDescription?.Invoke();
        bool switched = _selected != id; _selected = id; _property = property;
        if (switched) RenderRows(); else PaintRows(); Inspect(); LocateObjectSource(field); PersistWorkspace();
    }
}