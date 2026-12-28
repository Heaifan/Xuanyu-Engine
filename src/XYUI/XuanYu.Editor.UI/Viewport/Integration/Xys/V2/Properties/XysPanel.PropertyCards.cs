using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using System.Text.Json.Nodes;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.UI.Right;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private Control PropertyObjectHead(JsonObject property, int count)
    {
        var crumb = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Md };
        foreach (string label in new[] { "XYS", "属性库", ResourceName(property) })
        {
            if (crumb.Children.Count > 0) crumb.Children.Add(LeftSvgIcon.Create("Controls/chevron-right", 12));
            crumb.Children.Add(PropertyText(label, 11, EditorTheme.TextSub));
        }
        var name = new StackPanel { Spacing = EditorSpacing.Xs, VerticalAlignment = VerticalAlignment.Center };
        name.Children.Add(PropertyText(ResourceName(property), 20, EditorTheme.TextMain, true));
        var meta = new StackPanel { Spacing = EditorSpacing.Xs, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
        meta.Children.Add(PropertyText(DisplayJson(property["type"]), 12, EditorTheme.Accent));
        meta.Children.Add(PropertyText($"{count} 个组件引用", 11, EditorTheme.TextSub));
        foreach (var child in meta.Children.OfType<TextBlock>()) child.TextAlignment = TextAlignment.Right;
        var line = new Grid { ColumnDefinitions = new("40,*,Auto"), ColumnSpacing = EditorSpacing.Lg, Height = 48 };
        Place(line, PropertyIcon(40), 0); Place(line, name, 0, 1); Place(line, meta, 0, 2);
        var content = new StackPanel { Spacing = EditorSpacing.Lg, Children = { crumb, line } };
        return new Border { BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,0,0,1), Padding = new Thickness(0,0,0,EditorSpacing.Lg), Child = content };
    }
    private static Border PropertyIcon(double size) => new()
    {
        Width = size, Height = size, CornerRadius = EditorControlStyles.Radius,
        Background = EditorTheme.AccentSoft, Child = PropertyGlyph("Types/tag", size > 30 ? 20 : 16)
    };
    private static Control PropertyGlyph(string key, int size)
    {
        var icon = LeftSvgIcon.Create(key, size); icon.Stroke = EditorTheme.Accent; return icon;
    }
    private static TextBlock PropertyText(string text, double size, IBrush color, bool bold = false) => new()
    {
        Text = text, FontSize = size, Foreground = color, FontWeight = bold ? FontWeight.SemiBold : FontWeight.Normal,
        TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center
    };
    private Control PropertyCard(string title, string key, StackPanel body)
    {
        var group = new RightPropertyGroup(title);
        group.AddControl(body);
        group.SetExpanded(!_collapsedInspector.Contains(key));
        group.ExpandedChanged += expanded =>
        { if (expanded) _collapsedInspector.Remove(key); else _collapsedInspector.Add(key); };
        return group;
    }
    private static Control DefinitionRow(string label, Control input)
    {
        if (input is TextBox text) text.FontSize = 13;
        return PropertyFormRow(label, input, 82, 13);
    }
    private static Control PropertyFormRow(string label, Control input, double width, double size)
    {
        var row = EditorInspectorRows.Create(label, width == 74 ? null : width, 28, fontSize: size);
        input.HorizontalAlignment = HorizontalAlignment.Stretch;
        Place(row, input, 0, 1); return row;
    }
    private static Control ReadOnlyValue(string text)
    {
        var field = new Border
        {
            Height = EditorControlStyles.Height, Background = EditorTheme.PanelHeaderBg, BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(1), CornerRadius = EditorControlStyles.Radius, Padding = new Thickness(EditorSpacing.Md,0),
            Child = PropertyText(text, EditorFontStyles.Body, EditorTheme.TextSub)
        };
        ToolTip.SetTip(field, text); return field;
    }
    private static Control PropertyNote(string text)
    {
        var note = Hint(text); note.Margin = new Thickness(0); note.FontSize = 11;
        var row = new Grid { ColumnDefinitions = new("16,*"), ColumnSpacing = EditorSpacing.Sm, Margin = new Thickness(0,EditorSpacing.Lg,0,0) };
        Place(row, ToolGlyph("M8 1 A7 7 0 1 1 8 15 A7 7 0 1 1 8 1 M8 7 V11 M8 4 V5"), 0); Place(row, note, 0, 1); return row;
    }
}