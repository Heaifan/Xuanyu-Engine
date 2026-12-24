using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private Control BuildEditorLayout()
    {
        var left = new StackPanel { Spacing = 5, MinWidth = 0 };
        left.Children.Add(SectionLabel("公式预览"));
        _preview.HorizontalContentAlignment = HorizontalAlignment.Center;
        _preview.VerticalContentAlignment = VerticalAlignment.Center;
        left.Children.Add(new Border { Background = EditorTheme.PanelHeaderBg, Padding = new Thickness(6),
            BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(1), CornerRadius = EditorControlStyles.Radius,
            Child = new ScrollViewer { Content = _preview, MinHeight = 60, MaxHeight = 84,
                HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Center,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto } });
        left.Children.Add(SectionLabel("表达式源码"));
        _expression.MaxHeight = 82; left.Children.Add(_expression);
        left.Children.Add(new ScrollViewer { Content = _suggestions, MaxHeight = 60 });
        left.Children.Add(BuildInsertBar());
        var right = new StackPanel { Spacing = 6, MinWidth = 0 };
        right.Children.Add(SectionLabel("数学函数库")); right.Children.Add(BuildLibrary());
        var grid = new Grid { ColumnDefinitions = new("3*,1,2*"), ColumnSpacing = 9 };
        EditorPropertyChoices.Place(grid, left, 0);
        EditorPropertyChoices.Place(grid, new Border { Background = EditorTheme.Border }, 1);
        EditorPropertyChoices.Place(grid, right, 2);
        return grid;
    }
    private static TextBlock SectionLabel(string text) => new()
    { Text = text, FontFamily = EditorFontStyles.Ui, FontWeight = FontWeight.SemiBold,
        Foreground = EditorTheme.TextMain, FontSize = EditorFontStyles.Secondary };
}
