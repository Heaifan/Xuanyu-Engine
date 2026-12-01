using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.VisualTree;

namespace XuanYu.Editor.UI;

internal sealed class CenteredEditorDialog
{
    public string Title { get; init; } = "玄域引擎";
    public Control Content { get; init; } = null!;
    public Control? Footer { get; init; }
    private Window? _window;

    public void ShowAt(Control anchor)
    {
        if (_window is { } current) { current.Activate(); return; }
        if (TopLevel.GetTopLevel(anchor) is not Window owner)
            throw new InvalidOperationException("找不到对话框所属窗口。");
        double maxWidth = Math.Max(280, owner.ClientSize.Width * .65);
        double maxHeight = Math.Max(220, owner.ClientSize.Height * .68);
        var scroll = new ScrollViewer { Content = Content, Padding = new Thickness(12),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            MaxHeight = Math.Max(140, maxHeight - (Footer is null ? 24 : 88)) };
        var layout = new Grid { RowDefinitions = new("*,Auto") };
        layout.Children.Add(scroll);
        Border? footer = null;
        if (Footer is { } actions)
        {
            footer = new Border { Child = actions, Padding = new Thickness(12,8),
                Background = EditorTheme.PanelHeaderBg, BorderBrush = EditorTheme.Border,
                BorderThickness = new Thickness(0,1,0,0) };
            Grid.SetRow(footer,1); layout.Children.Add(footer);
        }
        var dialog = new Window
        {
            Title = Title, Content = layout, CanResize = false, ShowInTaskbar = false,
            SizeToContent = SizeToContent.WidthAndHeight, MaxWidth = maxWidth, MaxHeight = maxHeight,
            Background = EditorTheme.PanelBg, WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        ApplyTheme(dialog); _window = dialog;
        dialog.Opened += (_, _) =>
        {
            if (layout.GetVisualDescendants().OfType<TextBox>().FirstOrDefault() is { } input)
            { input.Focus(); input.SelectAll(); }
        };
        dialog.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { e.Handled = true; dialog.Close(); }
        };
        dialog.Closed += (_, _) =>
        { scroll.Content = null; if (footer is not null) footer.Child = null; _window = null; };
        _ = dialog.ShowDialog(owner);
    }

    private static void ApplyTheme(Window dialog)
    {
        dialog.Styles.Add(new Style(s=>s.OfType<TextBlock>()) { Setters =
            { new Setter(TextBlock.FontSizeProperty,12d), new Setter(TextBlock.ForegroundProperty,EditorTheme.TextMain) } });
        dialog.Styles.Add(new Style(s=>s.OfType<TextBox>()) { Setters =
            { new Setter(TextBox.FontSizeProperty,12d), new Setter(TextBox.MinHeightProperty,28d),
                new Setter(TextBox.BorderBrushProperty,EditorTheme.Border) } });
        dialog.Styles.Add(new Style(s=>s.OfType<ComboBox>()) { Setters =
            { new Setter(ComboBox.FontSizeProperty,12d), new Setter(ComboBox.MinHeightProperty,28d),
                new Setter(ComboBox.BorderBrushProperty,EditorTheme.Border) } });
        dialog.Styles.Add(new Style(s=>s.OfType<Button>()) { Setters =
            { new Setter(Button.FontSizeProperty,12d), new Setter(Button.MinHeightProperty,28d) } });
    }

    public void Hide() => _window?.Close();
}