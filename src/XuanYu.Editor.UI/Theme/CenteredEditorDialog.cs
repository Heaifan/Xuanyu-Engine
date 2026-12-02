using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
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
            MaxHeight = Math.Max(140, maxHeight - (Footer is null ? 32 : 78)) };
        var layout = new Grid { RowDefinitions = new("*,Auto") };
        layout.Children.Add(scroll);
        Border? footer = null;
        if (Footer is { } actions)
        {
            actions.HorizontalAlignment = HorizontalAlignment.Right;
            footer = new Border { Child = actions, Padding = new Thickness(12, 8, 12, 10),
                Background = EditorTheme.PanelBg };
            Grid.SetRow(footer,1); layout.Children.Add(footer);
        }
        var dialog = new Window
        {
            Title = Title, CanResize = false, ShowInTaskbar = false,
            SizeToContent = SizeToContent.WidthAndHeight, MinWidth = Math.Min(320, maxWidth),
            MaxWidth = maxWidth, MaxHeight = maxHeight,
            Background = EditorTheme.PanelBg, WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        dialog.Content = EditorDialogChrome.Frame(dialog, layout);
        _window = dialog;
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

    public void Hide() => _window?.Close();
}