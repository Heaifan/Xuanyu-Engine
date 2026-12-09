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
            _commitField = null; _fieldPending = null; _rows.Children.Clear(); _rowViews.Clear();
            string search = _search.Text ?? "";
            RefreshAssetSummary();
            foreach (var obj in _objects.Objects)
            {
                bool match = obj.Name.Contains(search, StringComparison.OrdinalIgnoreCase);
                var properties = obj.Properties.Where(p => match || p.Name.Contains(search, StringComparison.OrdinalIgnoreCase)).ToArray();
                if (!match && properties.Length == 0) continue;
                bool open = _expanded.Contains(obj.Id) || search.Length > 0;
                ObjectRow(obj, open);
                if (open) for (int i = 0; i < properties.Length; i++) PropertyRow(obj.Id, properties[i], i == properties.Length - 1);
            }
            _empty.IsVisible = _rowViews.Count == 0; _empty.Content = _empty.IsVisible ? EmptyObjects(search) : null;
            PaintRows(); }
        finally { _rendering = false; }
    }
    private void ObjectRow(XylExperimentObject obj, bool open)
    {
        var grid = Cells(); var name = new Grid { ColumnDefinitions = new("24,18,*") };
        var arrow = new Button { Content = LeftSvgIcon.Create(open ? "Controls/chevron-down" : "Controls/chevron-right", 12),
            Padding = new Thickness(0), Height = 28, MinWidth = 0, Background = Brushes.Transparent, BorderThickness = new Thickness(0) };
        arrow.Click += (_, _) => { Select(obj.Id, null); Toggle(obj.Id); };
        name.Children.Add(arrow); Cell(name, LeftSvgIcon.Create("Types/xyl-object", 14), 1);
        var field = Field(obj.Id, null, "name", () => _objects.Get(obj.Id).Name, text => _objects.Rename(obj.Id, text), true);
        field.Foreground = XylExperimentPalette.Object.Accent; Cell(name, field, 2);
        Cell(grid, name, 0); Cell(grid, Caption($"{obj.Properties.Count} 项"), 1);
        Cell(grid, Caption("对象"), 3); Append(grid, obj.Id, null);
    }
    private void PropertyRow(Guid id, XylExperimentProperty property, bool last)
    {
        Guid key = property.Id; XylExperimentProperty Current() => _objects.GetProperty(id, key);
        var grid = Cells(); var name = new Grid { ColumnDefinitions = new("Auto,*") };
        name.Children.Add(new LeftTreeGuide(1, [], last, true));
        Cell(name, Field(id, key, "name", () => Current().Name, text => _objects.EditProperty(id, key, p => p with { Name = text })), 1);
        Cell(grid, name, 0); var value = Field(id, key, "value", () => XylEditRow.FormatValue(Current().Value), text => _objects.SetValue(id, key, text));
        Cell(grid, value, 1); Cell(grid, Field(id, key, "unit", () => Current().Unit, text => _objects.EditProperty(id, key, p => p with { Unit = text })), 2);
        var type = new ComboBox { ItemsSource = new[] { "float64", "boolean" }, SelectedIndex = property.Value.IsBoolean ? 1 : 0 };
        EditorSelectionStyles.ApplyCombo(type); type.GotFocus += (_, _) => Select(id, key, "value");
        type.AddHandler(PointerPressedEvent, (_, _) => Select(id, key, "value"), RoutingStrategies.Tunnel);
        type.SelectionChanged += (_, _) =>
        {
            if (_rendering || type.SelectedIndex < 0 || Current().Value.IsBoolean == (type.SelectedIndex == 1)) return;
            try
            {
                RequireObjectClean(); _objects.SetType(id, key, type.SelectedIndex == 1);
                value.Text = XylEditRow.FormatValue(Current().Value); ObjectChanged(); LocateObjectField(id, key, "value");
                _status("类型已更新，数值已初始化。");
            }
            catch (Exception error) { type.SelectedIndex = Current().Value.IsBoolean ? 1 : 0; _status(error.Message); }
        };
        Cell(grid, type, 3); Append(grid, id, key);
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
        _selected = id; _property = property; PaintRows(); Inspect(); LocateObjectSource(field); PersistWorkspace();
    }
}