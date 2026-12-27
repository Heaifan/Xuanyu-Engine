using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private static Control EmptyCard(string title, string description, string geometry, Action action, bool primary = false)
    {
        var glyph = ToolGlyph(geometry); glyph.Stroke = EditorTheme.Accent;
        var head = new Grid { ColumnDefinitions = new("34,*"), ColumnSpacing = EditorSpacing.Md };
        Place(head, new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(4), Background = EditorTheme.AccentSoft,
            Child = glyph }, 0);
        var label = EmptyText(title, 14, true); label.TextAlignment = TextAlignment.Left; label.VerticalAlignment = VerticalAlignment.Center;
        Place(head, label, 0, 1);
        var detail = EmptyText(description, 11); detail.TextAlignment = TextAlignment.Left;
        var create = EmptyText("创建", 12); create.TextAlignment = TextAlignment.Left; create.Foreground = EditorTheme.Accent;
        var body = new StackPanel { Spacing = EditorSpacing.Md, Children = { head, detail, new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs, Children = { EditorIconGlyphs.Create(EditorIconPaths.Add, 14, EditorTheme.Accent), create } } } };
        var button = new Button { Content = body, HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Top };
        TopToolRow.StyleButton(button); button.Height = double.NaN; button.MinHeight = 110; button.MinWidth = 0;
        button.Padding = new Thickness(EditorSpacing.Lg); button.Background = EditorTheme.PanelBg;
        button.BorderBrush = primary ? EditorTheme.Accent : EditorTheme.Border;
        ToolTip.SetTip(button, title); button.Click += (_, _) => action(); return button;
    }
    private static Control EmptyRelation(string[] labels)
    {
        var grid = new Grid { ColumnDefinitions = new("*,18,*,18,*"), Margin = new Thickness(EditorSpacing.Lg,EditorSpacing.Xs) };
        for (int i = 0; i < labels.Length; i++)
        {
            string geometry = i switch { 0 => "M4 2 H10 L13 5 V14 H4 Z M10 2 V5 H13", 1 => "M2 2 H14 V14 H2 Z M8 2 V14 M2 8 H14", _ => "M8 1 L14 5 V11 L8 15 2 11 V5 Z M2 5 L8 9 14 5 M8 9 V15" };
            var icon = ToolGlyph(geometry); icon.Stroke = EditorTheme.Accent; icon.HorizontalAlignment = HorizontalAlignment.Center;
            var body = new StackPanel { Spacing = EditorSpacing.Md, Children = { icon, EmptyText(labels[i], 12, true) } };
            Place(grid, new Border { Child = body, Padding = new Thickness(EditorSpacing.Sm,EditorSpacing.Lg), Background = EditorTheme.PanelBg,
                BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(1), CornerRadius = EditorControlStyles.Radius }, 0, i*2);
            if (i < labels.Length - 1)
            {
                var arrow = EditorIconGlyphs.Create(EditorIconPaths.Next, 16, EditorTheme.TextSub); arrow.VerticalAlignment = VerticalAlignment.Center;
                Place(grid, arrow, 0, i*2+1);
            }
        }
        return grid;
    }
}