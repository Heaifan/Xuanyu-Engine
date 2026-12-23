using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class ProjectResourceDock
{
    private ScrollViewer _treeScroll = null!;
    private readonly ContentControl _graphicContent = new() { IsVisible = false, HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
    private readonly StackPanel _graphicControls = new() { IsVisible = false, Spacing = 3 };
    private Button _treeView = null!, _tileView = null!;
    private ComboBox? _graphicMotion;
    private Action? _refreshGraphics;
    internal bool ShowingThumbnails => _graphicContent.IsVisible;

    private void BuildGraphicControls()
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        _treeView = new Button { Content = "树形" }; _tileView = new Button { Content = "缩略图" };
        TopToolRow.StyleButton(_treeView); TopToolRow.StyleButton(_tileView);
        _treeView.Click += (_, _) => ShowGraphicThumbnails(false); _tileView.Click += (_, _) => ShowGraphicThumbnails(true);
        row.Children.Add(_treeView); row.Children.Add(_tileView); _graphicControls.Children.Add(row);
    }

    internal void AttachGraphics(Control thumbnails, ComboBox motion, Action refresh, bool showTiles)
    {
        _graphicContent.Content = thumbnails; _graphicMotion = motion; _refreshGraphics = refresh;
        _graphicControls.Children.Add(motion); _graphicControls.IsVisible = true; motion.SelectionChanged += OnGraphicMotionChanged;
        _commands.ConfigureGraphicsTree(true, MotionFilter); ShowGraphicThumbnails(showTiles);
    }

    private bool? MotionFilter => _graphicMotion?.SelectedIndex switch { 0 => false, 1 => true, _ => null };
    private void OnGraphicMotionChanged(object? sender, SelectionChangedEventArgs e) => _commands.ConfigureGraphicsTree(true, MotionFilter);

    internal void ShowGraphicThumbnails(bool show)
    {
        if (_browserTabs[1].IsVisible) { SelectLibraryPage(show ? 1 : 0); if (show) _refreshGraphics?.Invoke(); return; }
        _graphicContent.IsVisible = show && _graphicContent.Content is not null; _treeScroll.IsVisible = !_graphicContent.IsVisible;
        TopToolRow.Paint(_treeView, !_graphicContent.IsVisible); TopToolRow.Paint(_tileView, _graphicContent.IsVisible);
        if (_graphicContent.IsVisible) _refreshGraphics?.Invoke();
    }

    internal void DetachGraphics()
    {
        if (_graphicMotion is null) return;
        _graphicMotion.SelectionChanged -= OnGraphicMotionChanged; _graphicControls.Children.Remove(_graphicMotion); _graphicMotion = null;
        _refreshGraphics = null; _graphicContent.Content = null; _graphicControls.IsVisible = false; ShowGraphicThumbnails(false);
        _commands.ConfigureGraphicsTree(false, null);
    }
}