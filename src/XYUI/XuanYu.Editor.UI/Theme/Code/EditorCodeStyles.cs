using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal static class EditorCodeStyles
{
    public const double LineHeight = 17;
    public const double FontSize = EditorFontStyles.CodeBody;
    public const double NumberSize = EditorFontStyles.CodeLineNumber;
    public static readonly Avalonia.Media.FontFamily Font = EditorFontStyles.Ui;

    public static string Number(int line) => line.ToString("D2", CultureInfo.InvariantCulture);
    public static int GutterWidth(int count) => 44 + 8 * Math.Max(0, Number(count).Length - 4);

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
        ScrollViewer.SetHorizontalScrollBarVisibility(editor, ScrollBarVisibility.Disabled);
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
        return grid;
    }
}
