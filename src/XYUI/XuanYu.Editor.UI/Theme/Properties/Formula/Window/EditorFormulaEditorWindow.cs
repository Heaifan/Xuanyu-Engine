using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditorWindow
{
    private Window? _window;

    internal void ShowAt(Control anchor, string title, Control content, Control? footer = null)
    {
        if (_window is { } current)
        {
            current.Activate();
            return;
        }

        if (TopLevel.GetTopLevel(anchor) is not Window owner)
            throw new InvalidOperationException("找不到公式编辑器所属窗口。");

        var scroll = new ScrollViewer
        {
            Content = content,
            Padding = new Thickness(12),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        var layout = new Grid { RowDefinitions = new("*,Auto") };
        layout.Children.Add(scroll);

        Border? footerBorder = null;
        if (footer is not null)
        {
            footer.HorizontalAlignment = HorizontalAlignment.Right;
            footerBorder = new Border
            {
                Child = footer,
                Padding = new Thickness(12, 8, 12, 10),
                Background = EditorTheme.PanelBg
            };
            Grid.SetRow(footerBorder, 1);
            layout.Children.Add(footerBorder);
        }

        var dialog = new Window
        {
            Title = title,
            Width = 1180,
            Height = 780,
            MinWidth = 960,
            MinHeight = 640,
            CanResize = true,
            ShowInTaskbar = false,
            SizeToContent = SizeToContent.Manual,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = EditorTheme.PanelBg
        };
        dialog.Content = EditorDialogChrome.Frame(dialog, layout, showWindowState: true);
        _window = dialog;
        dialog.Opened += (_, _) =>
        {
            if (layout.GetVisualDescendants().OfType<TextBox>().LastOrDefault() is { } input)
            {
                input.Focus();
                input.SelectAll();
            }
        };
        dialog.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                dialog.Close();
            }
        };
        dialog.Closed += (_, _) =>
        {
            scroll.Content = null;
            if (footerBorder is not null) footerBorder.Child = null;
            _window = null;
        };
        _ = dialog.ShowDialog(owner);
    }

    internal void Hide() => _window?.Close();
}
