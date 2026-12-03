using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using System.Text.Json.Nodes;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private Control PropertyObjectHead(JsonObject property, int count)
    {
        var crumb = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        foreach (string label in new[] { "XYS", "属性库", ResourceName(property) })
        {
            if (crumb.Children.Count > 0) crumb.Children.Add(LeftSvgIcon.Create("Controls/chevron-right", 12));
            crumb.Children.Add(PropertyText(label, 11, EditorTheme.TextSub));
        }
        var name = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
        name.Children.Add(PropertyText(ResourceName(property), 20, EditorTheme.TextMain, true));
        name.Children.Add(PropertyText(_resource, 11, EditorTheme.TextSub));
        var meta = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
        meta.Children.Add(PropertyText(DisplayJson(property["type"]), 12, EditorTheme.Accent));
        meta.Children.Add(PropertyText($"{count} 个组件引用", 11, EditorTheme.TextSub));
        foreach (var child in meta.Children.OfType<TextBlock>()) child.TextAlignment = TextAlignment.Right;
        var line = new Grid { ColumnDefinitions = new("40,*,Auto"), ColumnSpacing = 12, Height = 48 };
        Place(line, PropertyIcon(40), 0); Place(line, name, 0, 1); Place(line, meta, 0, 2);
        var content = new StackPanel { Spacing = 10, Children = { crumb, line } };
        return new Border { BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,0,0,1), Padding = new Thickness(0,0,0,12), Child = content };
    }
    private static Border PropertyIcon(double size) => new()
    {
        Width = size, Height = size, CornerRadius = EditorControlStyles.Radius,
        Background = EditorTheme.AccentSoft, Child = PropertyGlyph("Nodes/file", size > 30 ? 20 : 16)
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
        var arrow = new ContentControl { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        var caption = new Grid { ColumnDefinitions = new("*,Auto") };
        Place(caption, PropertyText(title, 13, EditorTheme.TextMain, true), 0); Place(caption, arrow, 0, 1);
        var header = new Button { Content = caption }; EditorContainerLayout.ConfigureFoldHeader(header);
        void Paint()
        {
            body.IsVisible = !_collapsedInspector.Contains(key);
            arrow.Content = LeftSvgIcon.Create(body.IsVisible ? "Controls/chevron-down" : "Controls/chevron-right", 12);
        }
        header.Click += (_, _) => { if (!_collapsedInspector.Add(key)) _collapsedInspector.Remove(key); Paint(); };
        Paint();
        var panel = new StackPanel { Children = { header, body } };
        var frame = EditorContainerLayout.Frame(panel); frame.ClipToBounds = true; return frame;
    }
    private static Control DefinitionRow(string label, Control input)
    {
        if (input is TextBox text) text.FontSize = 13;
        return PropertyFormRow(label, input, 82, 13);
    }
    private static Control PropertyFormRow(string label, Control input, double width, double size)
    {
        var row = new Grid { ColumnDefinitions = new("Auto,*") };
        row.ColumnDefinitions[0].Width = new GridLength(width); row.ColumnSpacing = 4;
        row.MinHeight = 28; input.HorizontalAlignment = HorizontalAlignment.Stretch;
        Place(row, PropertyText(label, size, EditorTheme.TextSub), 0); Place(row, input, 0, 1); return row;
    }
    private static Control ReadOnlyValue(string text) => new Border
    {
        Height = 28, Background = EditorTheme.PanelHeaderBg, BorderBrush = EditorTheme.Border,
        BorderThickness = new Thickness(1), CornerRadius = EditorControlStyles.Radius, Padding = new Thickness(8,0),
        Child = PropertyText(text, 13, EditorTheme.TextSub)
    };
    private static Control PropertyNote(string text)
    {
        var note = Hint(text); note.Margin = new Thickness(0); note.FontSize = 11;
        var row = new Grid { ColumnDefinitions = new("16,*"), ColumnSpacing = 5, Margin = new Thickness(0,12,0,0) };
        Place(row, ToolGlyph("M8 1 A7 7 0 1 1 8 15 A7 7 0 1 1 8 1 M8 7 V11 M8 4 V5"), 0); Place(row, note, 0, 1); return row;
    }
}