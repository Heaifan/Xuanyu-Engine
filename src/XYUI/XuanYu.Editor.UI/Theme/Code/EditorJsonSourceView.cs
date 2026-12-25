using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.VisualTree;
using XuanYu.Editor.Source;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorJsonSourceView : Grid
{
    public EditorJsonSourceView(TextBox source, TextBlock feedback, TextBlock position,
        string caption, Action format, Action discard, Action<string> report)
    {
        RowDefinitions = new("32,*,Auto");
        var bar = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 4 };
        Place(bar, new TextBlock { Text = caption, FontSize = 12, Foreground = EditorTheme.TextSub,
            VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }, 0);
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3 };
        tools.Children.Add(Icon("确认并格式化 JSON", "M5 2 L2 5 V7 L1 8 2 9 V11 L5 14 M11 2 L14 5 V7 L15 8 14 9 V11 L11 14", format));
        var copy = Icon("复制 JSON", "M5 5 H14 V14 H5 Z M2 11 V2 H11", null);
        copy.Click += async (_, _) =>
        {
            try { if (TopLevel.GetTopLevel(source)?.Clipboard is { } clipboard) await clipboard.SetTextAsync(source.Text ?? ""); }
            catch (Exception error) { report(error.Message); }
        };
        tools.Children.Add(copy);
        tools.Children.Add(Icon("切换自动换行", "M2 3H14 M2 7H11 Q15 7 15 11 Q15 14 11 14H5 M8 11L5 14L8 16", () => EditorCodeStyles.ToggleWrap(source)));
        tools.Children.Add(Icon("放弃未应用草稿", "M3 3 L13 13 M13 3 L3 13", discard));
        Place(bar, tools, 0, 1);
        Place(this, new Border { Child = bar, Background = EditorTheme.PanelHeaderBg, Padding = new Thickness(6,2), BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(0,0,0,1) }, 0);
        source.AcceptsReturn = true; source.TextWrapping = TextWrapping.Wrap;
        feedback.TextWrapping = TextWrapping.Wrap;
        var code = (Grid)EditorCodeStyles.Wrap(source, feedback, position);
        code.Background = EditorTheme.InputBg;
        source.Background = Brushes.Transparent;
        foreach (string key in new[] { "TextControlBackground", "TextControlBackgroundPointerOver", "TextControlBackgroundFocused" })
            source.Resources[key] = Brushes.Transparent;
        var line = new XysCodeCurrentLine(source); Grid.SetColumn(line, 1); code.Children.Insert(1, line);
        Place(this, code, 1);
        var footer = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 4 };
        Place(footer, feedback, 0); Place(footer, position, 0, 1);
        Place(this, new Border { Child = footer, Background = EditorTheme.PanelHeaderBg, MinHeight = 24, Padding = new Thickness(6,2),
            BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,1,0,0) }, 2);
    }
    internal static void BindLive(TextBox source, DispatcherTimer timer, Func<bool> changed,
        Action flush, Action position)
    {
        timer.Tick += (_, _) => flush();
        source.TextChanged += (_, _) =>
        {
            position();
            timer.Stop();
            if (changed()) timer.Start();
        };
        source.GotFocus += (_, _) => position();
        source.PropertyChanged += (_, e) =>
        { if (e.Property == TextBox.CaretIndexProperty) position(); };
    }
    internal static void Reveal(TextBox source, JsonSourceRange range)
    {
        source.CaretIndex = range.Start;
        source.SelectionStart = source.SelectionEnd = range.Start;
        string? text = source.Text;
        Dispatcher.UIThread.Post(() =>
        {
            if (source.Text != text || source.CaretIndex != range.Start) return;
            if (source.GetVisualDescendants().OfType<TextPresenter>().FirstOrDefault() is { } presenter)
                presenter.BringIntoView(presenter.TextLayout.HitTestTextPosition(range.Start));
        }, DispatcherPriority.Loaded);
    }
    private static Button Icon(string tip, string geometry, Action? action)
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
    private static void Place(Grid grid, Control child, int row, int column = 0)
    { Grid.SetRow(child, row); Grid.SetColumn(child, column); grid.Children.Add(child); }
}