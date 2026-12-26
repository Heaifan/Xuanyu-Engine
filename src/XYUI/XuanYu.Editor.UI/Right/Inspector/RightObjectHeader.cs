using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI.Right;

public sealed class RightObjectHeader : Border
{
    private readonly TextBlock _name, _context;

    public RightObjectHeader(
        RightInspectorSnapshot info, Func<string, int, Control>? iconFactory = null)
        : this(info.Name, $"{info.ObjectType} · {info.Context}", iconFactory?.Invoke(info.IconKey, 16)) { }

    public RightObjectHeader(string name, string context, Control? glyph = null, IBrush? nameColor = null)
    {
        Height = 44;
        BorderBrush = EditorTheme.Border;
        BorderThickness = new Thickness(0, 0, 0, 1);
        Padding = new Thickness(8, 3);
        glyph ??= MakeFallbackIcon();
        glyph.HorizontalAlignment = HorizontalAlignment.Center;
        glyph.VerticalAlignment = VerticalAlignment.Center;
        var icon = new Border
        {
            Width = 28,
            Height = 28,
            Background = EditorTheme.AccentSoft,
            CornerRadius = new CornerRadius(4),
            Child = glyph
        };
        _name = Label(name, nameColor ?? EditorTheme.TextMain, EditorFontStyles.Secondary, FontWeight.SemiBold);
        _context = Label(context, EditorTheme.TextSub, EditorFontStyles.Caption, FontWeight.Normal);
        var details = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 1,
            Children =
            {
                _name, _context
            }
        };
        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("28,*"),
            ColumnSpacing = 7
        };
        Grid.SetColumn(details, 1);
        grid.Children.Add(icon);
        grid.Children.Add(details);
        Child = grid;
    }

    public void UpdateIdentity(string name, string context)
    {
        _name.Text = name; ToolTip.SetTip(_name, name);
        _context.Text = context; ToolTip.SetTip(_context, context);
    }

    private static TextBlock Label(string text, IBrush color, double size, FontWeight weight)
    {
        var label = new TextBlock
        {
            Text = text,
            FontFamily = EditorFontStyles.Ui,
            Foreground = color,
            FontSize = size,
            FontWeight = weight,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        ToolTip.SetTip(label, text);
        return label;
    }

    private static Control MakeFallbackIcon() => new TextBlock
    {
        Text = "◇",
        FontFamily = EditorFontStyles.Ui,
        FontSize = EditorFontStyles.Hero,
        Foreground = EditorTheme.Accent,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center
    };
}
