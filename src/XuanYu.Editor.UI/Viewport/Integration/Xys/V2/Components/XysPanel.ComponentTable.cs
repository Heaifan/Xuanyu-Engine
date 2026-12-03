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
        var crumb = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        foreach (string label in new[] { "XYS", "组件库", ResourceName(component) })
        {
            if (crumb.Children.Count > 0) crumb.Children.Add(LeftSvgIcon.Create("Controls/chevron-right", 12));
            crumb.Children.Add(PropertyText(label, 11, EditorTheme.TextSub));
        }
        var icon = new Border { Width = 40, Height = 40, CornerRadius = EditorControlStyles.Radius,
            Background = EditorTheme.AccentSoft, Child = PropertyGlyph("Types/data", 20) };
        var name = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
        name.Children.Add(PropertyText(ResourceName(component), 20, EditorTheme.TextMain, true));
        name.Children.Add(PropertyText(_resource, 11, EditorTheme.TextSub));
        var line = new Grid { ColumnDefinitions = new("40,*,Auto"), ColumnSpacing = 12, Height = 48 };
        Place(line, icon, 0); Place(line, name, 0, 1);
        Place(line, PropertyText($"{count} 个属性引用", 12, EditorTheme.Accent), 0, 2);
        var content = new StackPanel { Spacing = 10, Children = { crumb, line } };
        return new Border { BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,0,0,1),
            Padding = new Thickness(0,0,0,12), Child = content };
    }
    private Control ComponentTableTools()
    {
        var bar = new WrapPanel { Margin = new Thickness(12, 12, 12, 10) };
        var add = LabeledCommand("添加属性", "M8 2 V14 M2 8 H14", AddV2Property);
        add.Margin = new Thickness(0, 0, 6, 0); bar.Children.Add(add);
        foreach (var (tip, path, action) in new (string, string, Action)[]
        {
            ("上移", "M8 14 V2 M3 7 L8 2 13 7", () => MoveV2Property(-1)),
            ("下移", "M8 2 V14 M3 9 L8 14 13 9", () => MoveV2Property(1)),
            ("移除引用", "M3 7 H13 V9 H3 Z", RemoveV2Property)
        })
        {
            var button = IconCommand(tip, path, action);
            button.Margin = new Thickness(0, 0, 4, 0); bar.Children.Add(button);
        }
        return bar;
    }
    private Control ComponentTableRow(JsonObject definition, JsonObject use, string id)
    {
        bool selected = _field == id, overridden = use.ContainsKey("default");
        var value = overridden ? use["default"] : definition["default"];
        var button = Command("", () => { _field = id; Refresh(false); NavigateSource(); }, id);
        button.Height = 28; button.Padding = new Thickness(0); button.Margin = new Thickness(8, 5);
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
        var grid = new Grid { ColumnDefinitions = new("1.15*,*,1.05*"), ColumnSpacing = 6,
            Margin = header ? new Thickness(16,0,16,0) : new Thickness(7,0,7,0) };
        for (int i = 0; i < values.Length; i++)
        {
            var text = PropertyText(values[i], header ? 12 : 13,
                header ? EditorTheme.TextSub : selected ? EditorTheme.Accent : EditorTheme.TextMain, selected && i == 0);
            ToolTip.SetTip(text, values[i]); Place(grid, text, 0, i);
        }
        return grid;
    }
}