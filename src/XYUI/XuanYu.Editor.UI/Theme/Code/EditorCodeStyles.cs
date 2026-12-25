using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static class EditorCodeStyles
{
    public const double LineHeight = 20;
    public const double FontSize = EditorFontStyles.Body;
    public static readonly FontFamily Font = EditorFontStyles.Code;

    public static Control Footer(TextBlock feedback, TextBlock position)
    {
        feedback.TextWrapping = TextWrapping.Wrap;
        feedback.FontFamily = position.FontFamily = EditorFontStyles.Ui;
        feedback.FontSize = position.FontSize = EditorFontStyles.Caption;
        var grid = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 4 };
        Grid.SetColumn(position, 1);
        grid.Children.Add(feedback); grid.Children.Add(position);
        return new Border { Child = grid, Background = EditorTheme.PanelHeaderBg, MinHeight = 24,
            Padding = new Thickness(6,2), BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,1,0,0) };
    }


    internal static Button Icon(string tip, string geometry, Action? action)
    {
        var button = new Button { Width = 28, Content = new Avalonia.Controls.Shapes.Path
        { Data = StreamGeometry.Parse(geometry), Width = 16, Height = 16, Stretch = Stretch.Uniform,
            Stroke = EditorTheme.TextSub, StrokeThickness = 1.3, Fill = Brushes.Transparent,
            VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false } };
        TopToolRow.StyleButton(button); button.Width = 28; button.Padding = new Thickness(4,0);
        ToolTip.SetTip(button, tip); Avalonia.Automation.AutomationProperties.SetName(button, tip);
        if (action is not null) button.Click += (_, _) => action();
        return button;
    }
}
