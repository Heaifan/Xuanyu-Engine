using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using System.Text.Json.Nodes;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private Control ComponentObjectHead(JsonObject component, int count)
    {
        var crumb = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Md };
        foreach (string label in new[] { "XYS", "组件库", ResourceName(component) })
        {
            if (crumb.Children.Count > 0) crumb.Children.Add(LeftSvgIcon.Create("Controls/chevron-right", 12));
            crumb.Children.Add(PropertyText(label, 11, EditorTheme.TextSub));
        }
        var icon = new Border { Width = 40, Height = 40, CornerRadius = EditorControlStyles.Radius,
            Background = EditorTheme.AccentSoft, Child = PropertyGlyph("Types/blocks", 20) };
        var name = new StackPanel { Spacing = EditorSpacing.Xs, VerticalAlignment = VerticalAlignment.Center };
        name.Children.Add(PropertyText(ResourceName(component), 20, EditorTheme.TextMain, true));
        var line = new Grid { ColumnDefinitions = new("40,*,Auto"), ColumnSpacing = EditorSpacing.Lg, Height = 48 };
        Place(line, icon, 0); Place(line, name, 0, 1);
        Place(line, PropertyText($"{count} 个属性引用", 12, EditorTheme.Accent), 0, 2);
        var content = new StackPanel { Spacing = EditorSpacing.Lg, Children = { crumb, line } };
        return new Border { BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,0,0,1),
            Padding = new Thickness(0,0,0,EditorSpacing.Lg), Child = content };
    }
    private Control ComponentTableTools()
    {
        var bar = new WrapPanel { Margin = new Thickness(EditorSpacing.Lg) };
        var add = LabeledCommand("添加属性", EditorIconPaths.Add, AddV2Property);
        add.Margin = new Thickness(0, 0, EditorSpacing.Sm, 0); bar.Children.Add(add);
        foreach (var (tip, path, action) in new (string, string, Action)[]
        {
            ("上移", EditorSelectionGlyphs.ArrowUp, () => MoveV2Property(-1)),
            ("下移", EditorSelectionGlyphs.ArrowDown, () => MoveV2Property(1)),
            ("移除引用", EditorIconPaths.Unbind, RemoveV2Property)
        })
        {
            var button = IconCommand(tip, path, action);
            button.Margin = new Thickness(0, 0, EditorSpacing.Xs, 0); bar.Children.Add(button);
        }
        return bar;
    }
    private Control ComponentTableRow(JsonObject definition, JsonObject use, string id)
    {
        bool selected = _field == id, overridden = use.ContainsKey("default");
        var value = overridden ? use["default"] : definition["default"];
        var button = Command("", () => { _field = id; Refresh(false); NavigateSource(); }, id);
        button.Height = 28; button.Padding = new Thickness(0); button.Margin = new Thickness(EditorSpacing.Md, EditorSpacing.Sm);
        button.HorizontalAlignment = HorizontalAlignment.Stretch;
        button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        button.Content = ComponentColumns([ResourceName(definition) + (overridden ? " *" : ""),
            DisplayJson(definition["type"]), DisplayJson(value)], selected, false);
        button.Background = selected ? EditorTheme.AccentSoft : Brushes.Transparent;
        button.BorderBrush = selected ? EditorTheme.Accent : Brushes.Transparent;
        button.Resources["ButtonBackgroundPointerOver"] = selected ? EditorTheme.AccentSoft : EditorTheme.Hover;
        button.Resources["ButtonBorderBrushPointerOver"] = button.BorderBrush;
        button.Resources["ButtonBackgroundPressed"] = selected ? EditorTheme.AccentSoft : EditorTheme.Pressed;
        button.Resources["ButtonBorderBrushPressed"] = button.BorderBrush;
        return new Border { Child = button, BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,0,0,1) };
    }
    private static Control ComponentColumns(string[] values, bool selected, bool header)
    {
        // 表头与行内容使用相同有效宽度，选中边框不改变列位置。
        var grid = new Grid { ColumnDefinitions = new("1.15*,*,1.05*"), ColumnSpacing = EditorSpacing.Sm,
            Margin = header ? new Thickness(EditorSpacing.Xl,0,EditorSpacing.Xl,0) : new Thickness(EditorSpacing.Md,0,EditorSpacing.Md,0) };
        for (int i = 0; i < values.Length; i++)
        {
            var text = PropertyText(values[i], header ? 12 : 13,
                header ? EditorTheme.TextSub : selected ? EditorTheme.Accent : EditorTheme.TextMain, selected && i == 0);
            ToolTip.SetTip(text, values[i]); Place(grid, text, 0, i);
        }
        return grid;
    }
}