using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private static Control BatchHeading(string text)
    {
        var title = Label(text); title.FontWeight = FontWeight.SemiBold; title.Foreground = EditorTheme.TextMain;
        return new Border { Background = XylExperimentPalette.Model.Header, Padding = new Thickness(EditorSpacing.Md, EditorSpacing.Sm),
            CornerRadius = EditorControlStyles.Radius, Child = title };
    }

    private static ScrollViewer BatchScroll(Control content) => new()
    {
        Content = content, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalContentAlignment = HorizontalAlignment.Stretch
    };

    private void ShowBatchSettingsWindow(string name, Grid body, Action commit)
    {
        var owner = TopLevel.GetTopLevel(this) as Window ?? throw new InvalidOperationException("找不到所属窗口。");
        double width = Math.Min(1080, owner.ClientSize.Width * .94), height = Math.Min(650, owner.ClientSize.Height * .84);
        // 窄窗口保留三个区域的可读宽度，仅在必要时允许整体横向滚动。
        body.Width = Math.Max(760, width - 32);
        var viewport = new ScrollViewer { Content = body, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch, Padding = new Thickness(EditorSpacing.Lg) };
        viewport.SizeChanged += (_, _) => body.Width = Math.Max(760, viewport.Bounds.Width - 24);
        var window = new Window { Title = "实验输入设置 · " + name, Width = width, Height = height,
            MinWidth = Math.Min(800, width), MinHeight = Math.Min(440, height), CanResize = true, ShowInTaskbar = false,
            Background = EditorTheme.PanelBg, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        var error = Label(""); error.Foreground = XylExperimentPalette.Error;
        var hint = Label("仅提交勾选参数；未勾选参数保持原配置。");
        var footer = new Grid { ColumnDefinitions = new("*,Auto,Auto"), ColumnSpacing = EditorSpacing.Md, Margin = new Thickness(EditorSpacing.Lg, EditorSpacing.Sm, EditorSpacing.Lg, EditorSpacing.Lg) };
        var cancel = ButtonFor("取消", () => window.Close());
        var apply = ButtonFor("应用全部设置", () =>
        {
            try { commit(); window.Close(); }
            catch (Exception ex) { error.Text = ex.Message; }
        });
        apply.Foreground = XylExperimentPalette.Experiment.Accent; apply.BorderBrush = XylExperimentPalette.Experiment.Accent;
        Place(footer, new StackPanel { Spacing = EditorSpacing.Micro, Children = { hint, error } }, 0, 0);
        Place(footer, cancel, 0, 1); Place(footer, apply, 0, 2);
        var layout = new Grid { RowDefinitions = new("*,Auto") };
        Place(layout, viewport, 0, 0); Place(layout, footer, 1, 0);
        window.Content = EditorDialogChrome.Frame(window, layout);
        window.KeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; window.Close(); } };
        _ = window.ShowDialog(owner);
    }
}