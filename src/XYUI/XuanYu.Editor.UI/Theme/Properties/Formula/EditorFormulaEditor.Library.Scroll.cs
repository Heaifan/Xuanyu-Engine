using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private readonly ScrollViewer _libraryViewer = new()
    {
        VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
    };

    private Control BuildLibraryScrollHost()
    {
        var viewer = _libraryViewer;
        viewer.Content = _libraryRows;
        var bar = new ScrollBar
        {
            Orientation = Orientation.Vertical,
            Width = 12,
            MinWidth = 12,
            AllowAutoHide = false,
            Background = EditorTheme.PanelHeaderBg,
            Foreground = EditorTheme.TextSub,
            IsVisible = false
        };
        bar.Resources["ScrollBarThumbBackgroundColor"] = EditorTheme.TextSub;
        bar.Resources["ScrollBarThumbFillPointerOver"] = EditorTheme.TextMain;
        bar.Resources["ScrollBarThumbFillPressed"] = EditorTheme.TextMain;
        bar.ValueChanged += (_, e) =>
        {
            if (Math.Abs(viewer.Offset.Y - e.NewValue) > 0.5)
                viewer.Offset = new Vector(viewer.Offset.X, e.NewValue);
        };
        viewer.ScrollChanged += (_, _) =>
        {
            bar.Maximum = Math.Max(0, viewer.Extent.Height - viewer.Viewport.Height);
            bar.ViewportSize = viewer.Viewport.Height;
            bar.Value = viewer.Offset.Y;
            bar.IsVisible = bar.Maximum > 0;
        };
        var host = new Grid { ColumnDefinitions = new("*,12"), ColumnSpacing = EditorSpacing.Xs, MinHeight = 0 };
        EditorPropertyChoices.Place(host, viewer, 0);
        EditorPropertyChoices.Place(host, bar, 1);
        return host;
    }
}
