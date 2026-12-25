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
            _commitField = null; _fieldPending = null; _rows.Children.Clear(); _rowViews.Clear(); _boundDisplayTypes.Clear(); _objectHeader.Children.Clear();
            string search = _search.Text ?? "";
            RefreshAssetSummary();
            foreach (var obj in _objects.Objects)
            {
                if (Bound(obj.Id)) { RenderBoundObject(obj, search); continue; }
                bool match = obj.Name.Contains(search, StringComparison.OrdinalIgnoreCase);
                var properties = obj.Properties.Where(p => match || p.Name.Contains(search, StringComparison.OrdinalIgnoreCase)).ToArray();
                if (!match && properties.Length == 0) continue;
                ObjectRow(obj);
                if (!_expanded.Contains(obj.Id) && search.Length == 0) continue;
                for (int i = 0; i < properties.Length; i++) PropertyRow(obj.Id, properties[i], i == properties.Length - 1 && search.Length != 0);
                if (search.Length == 0) AddPropertyRow(obj.Id);
            }
            _empty.IsVisible = _rows.Children.Count == 0; _empty.Content = _empty.IsVisible ? (_selected is null ? EmptyObjects(search) : Caption(search.Length > 0 ? "没有匹配属性" : "暂无属性 · 使用上方添加属性")) : null;
            PaintRows(); }
        finally { _rendering = false; }
    }
    private void ObjectRow(XylExperimentObject obj)
    {
        var grid = new Grid { ColumnDefinitions = new("*,Auto,Auto"), ColumnSpacing = 8 }; var name = new Grid { ColumnDefinitions = new("24,18,*") };
        var fold = new Button { Content = EditorSelectionGlyphs.CreateChevronIcon(_expanded.Contains(obj.Id)) }; TopToolRow.StyleButton(fold);
        fold.Width = 24; fold.MinWidth = 0; fold.Padding = new Thickness(0);
        fold.Click += (_, _) => Run(() => Toggle(obj.Id)); Cell(name, fold, 0);
        Cell(name, LeftSvgIcon.Create("Types/xyl-object", 14), 1);
        var field = Field(obj.Id, null, "name", () => _objects.Get(obj.Id).Name, text => _objects.Rename(obj.Id, text), true);
        field.IsReadOnly = Bound(obj.Id);
        field.Foreground = EditorTheme.TextMain; field.FontWeight = FontWeight.SemiBold; Cell(name, field, 2);
        Cell(grid, name, 0); Cell(grid, Caption($"{obj.Properties.Count} 项"), 1);
        Cell(grid, Caption(Bound(obj.Id) ? "XYS 绑定" : "独立对象"), 2);
        Append(grid, obj.Id, null);
    }
    private void AddPropertyRow(Guid id)
    {
        var button = new Button { Content = "＋ 添加属性", HorizontalAlignment = HorizontalAlignment.Left };
        TopToolRow.StyleButton(button);
        button.Click += (_, _) => Run(() => AddProperty(id));
        _rows.Children.Add(GuidedName(button, true));
    }
    private void PropertyRow(Guid id, XylExperimentProperty property, bool last)
    {
        Guid key = property.Id; XylExperimentProperty Current() => _objects.GetProperty(id, key);
        var grid = Cells();
        Cell(grid, GuidedName(Caption(property.Name), last), 0); var value = PropertyValueField(id, key, property);
        Cell(grid, value, 2); Cell(grid, Field(id, key, "unit", () => Current().Unit, text => _objects.EditProperty(id, key, p => p with { Unit = text })), 3);
        Cell(grid, Caption(property.Value.IsBoolean ? "boolean" : "float64"), 1);
        if (!last) AddPropertyDivider(grid, 1); Append(grid, id, key);
    }
    private static void AddPropertyDivider(Grid grid, int depth)
    {
        var line = new Border { Height = 1, Background = XylExperimentPalette.GridLine,
            Margin = new Thickness(depth * EditorContainerStyles.TreeIndent + 12, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Bottom, IsHitTestVisible = false };
        Grid.SetColumnSpan(line, 4); grid.Children.Add(line);
    }
    private static Grid GuidedName(Control content, bool last, int depth = 1, bool continuation = false)
    {
        var guide = new LeftTreeGuide(depth, depth == 2 ? [continuation] : [], last);
        var row = new Grid { ColumnDefinitions = new("Auto,*"), Children = { guide } };
        Cell(row, content, 1); return row;
    }
    private void Append(Grid grid, Guid id, Guid? property, Panel? parent = null)
    {
        var row = new Border { Child = grid, MinHeight = 28, BorderBrush = XylExperimentPalette.GridLine,
            BorderThickness = new Thickness(2, 0, 0, 1) };
        row.AddHandler(PointerPressedEvent, (_, _) => Select(id, property), RoutingStrategies.Tunnel);
        // 子控件已选择具体字段时，父行不得再覆盖源码定位。
        row.AddHandler(GotFocusEvent, (_, _) =>
        { if (_selected != id || _property != property) Select(id, property); }, RoutingStrategies.Bubble);
        row.ContextMenu = ObjectMenu(id, property); _rowViews.Add((row, id, property)); (parent ?? _rows).Children.Add(row);
    }
    private void PaintRows()
    {
        int index = 0; foreach (var item in _rowViews)
        {
            bool selected = item.Id == _selected && item.Property == _property;
            bool alternate = item.Property is not null && index++ % 2 != 0;
            item.Row.Background = selected ? EditorTheme.AccentSoft : item.Property is null ? XylExperimentPalette.Object.Header :
                alternate ? XylExperimentPalette.Zebra : EditorTheme.PanelBg;
            item.Row.BorderBrush = selected || item.Property is null ? XylExperimentPalette.Object.Accent : XylExperimentPalette.GridLine;
            item.Row.BorderThickness = selected ? new Thickness(2, 0, 0, 0) : new Thickness(2, 0, 0, item.Property is null ? 1 : 0);
        }
    }
    private void Select(Guid id, Guid? property, string field = "id")
    {
        if (_rendering) return;
        if (_selected == id && _property == property) { LocateObjectSource(field); return; }
        if (!_sourceDraft) _commitDescription?.Invoke();
        _selected = id; _property = property;
        PaintRows(); Inspect(); LocateObjectSource(field); PersistWorkspace();
    }
}