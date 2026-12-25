using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Interactivity;

namespace XuanYu.Editor.UI;

internal static class EditorCodeStyles
{
    public const double LineHeight = 20;
    public const double FontSize = EditorFontStyles.Body;
    public const double NumberSize = EditorFontStyles.CodeLineNumber;
    public static readonly Avalonia.Media.FontFamily Font = EditorFontStyles.Code;

    public static string Number(int line) => line.ToString(CultureInfo.InvariantCulture);
    public static int GutterWidth(int count) => 28 + 8 * Math.Max(0, Number(count).Length - 2);

    public static Control Footer(TextBlock feedback, TextBlock position)
    {
        feedback.TextWrapping = TextWrapping.Wrap;
        var grid = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 4 };
        Grid.SetColumn(position, 1);
        grid.Children.Add(feedback); grid.Children.Add(position);
        return new Border { Child = grid, Background = EditorTheme.PanelHeaderBg, MinHeight = 24,
            Padding = new Thickness(6,2), BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,1,0,0) };
    }

    public static void ToggleWrap(TextBox editor)
    {
        editor.Classes.Add("code-wrap-manual");
        editor.TextWrapping = editor.TextWrapping == TextWrapping.NoWrap ? TextWrapping.Wrap : TextWrapping.NoWrap;
    }

    public static Control Wrap(TextBox editor, params TextBlock[] hints)
    {
        editor.FontFamily = Font;
        editor.FontSize = FontSize;
        editor.LineHeight = LineHeight;
        editor.AcceptsTab = true;
        editor.Padding = new Thickness(4, 2);
        editor.MinHeight = 0;
        editor.MinWidth = 0;
        editor.VerticalContentAlignment = VerticalAlignment.Top;
        editor.Background = EditorTheme.InputBg;
        editor.Foreground = EditorTheme.TextMain;
        ScrollViewer.SetHorizontalScrollBarVisibility(editor, ScrollBarVisibility.Auto);
        ScrollViewer.SetVerticalScrollBarVisibility(editor, ScrollBarVisibility.Auto);
        foreach (var hint in hints)
        {
            hint.FontFamily = Font;
            hint.FontSize = NumberSize;
            hint.Margin = new Thickness(4, 1);
        }
        var grid = new Grid { ColumnDefinitions = new("Auto,*"), ClipToBounds = true };
        grid.Children.Add(new EditorCodeGutter(editor));
        Grid.SetColumn(editor, 1);
        grid.Children.Add(editor);
        grid.SizeChanged += (_, _) =>
        {
            if (!editor.Classes.Contains("code-wrap-manual"))
                editor.TextWrapping = grid.Bounds.Width < 400 ? TextWrapping.Wrap : TextWrapping.NoWrap;
        };
        editor.AddHandler(InputElement.PointerWheelChangedEvent, (_, e) =>
        {
            if (e.KeyModifiers != KeyModifiers.Control || e.Delta.Y == 0) return;
            editor.FontSize = Math.Clamp(editor.FontSize + Math.Sign(e.Delta.Y), 10, 20);
            editor.LineHeight = editor.FontSize + 7;
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
        return grid;
    }
}
