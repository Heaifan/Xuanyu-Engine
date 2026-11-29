using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly Grid _leftLayout = new() { RowDefinitions = new("0,*,6,190") };
    private Control BuildLayout()
    {
        var root = new Grid { RowDefinitions = new("*,22") };
        var columns = new Grid { ColumnDefinitions = new("222,6,*,6,180") };
        columns.ColumnDefinitions[0].MinWidth = 170;
        columns.ColumnDefinitions[2].MinWidth = 320;
        columns.ColumnDefinitions[4].MinWidth = 150;
        var left = _leftLayout;
        Place(left, _rig, 0); Place(left, _leftMode, 1);
        Place(left, Split(GridResizeDirection.Rows), 2); Place(left, BuildLayers(), 3);
        var right = new Grid { RowDefinitions = new("*,6,100") };
        Place(right, _rightMode, 0); Place(right, Split(GridResizeDirection.Rows), 1);
        Place(right, Section("资产预览", _thumbnail), 2);
        Place(columns, left, 0, 0); Place(columns, Split(GridResizeDirection.Columns), 0, 1);
        Place(columns, BuildCanvas(), 0, 2); Place(columns, Split(GridResizeDirection.Columns), 0, 3);
        Place(columns, right, 0, 4);
        Place(_body, columns, 0); Place(_body, _timelineSplit, 1); Place(_body, _timeline, 2);
        Place(root, _body, 0); Place(root, new Border { Background = EditorTheme.PanelHeaderBg,
            Padding = new Thickness(8, 0), Child = _status }, 1);
        return root;
    }

    private Control BuildModeToolbar()
    {
        var modes = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4,
            VerticalAlignment = VerticalAlignment.Center };
        _animation.Content = "动画编辑";
        StyleButton(_vector); StyleButton(_animation);
        modes.Children.Add(WorkspacePanelHeader.CreateLabel("XYV"));
        modes.Children.Add(_vector); modes.Children.Add(_animation);
        modes.Children.Add(new Border { Width = 1, Height = 20, Background = EditorTheme.Border,
            Margin = new Thickness(3, 0), VerticalAlignment = VerticalAlignment.Center });
        modes.Children.Add(_toolbar); return modes;
    }

    private void SetMode(bool animation)
    {
        if (_animationMode && !animation) ExitAnimation();
        _leftMode.Content = _library;
        _rig.IsVisible = animation; _leftLayout.RowDefinitions[0].Height = new GridLength(animation ? 28 : 0);
        _rightMode.Content = animation ? _rigProperties : _properties;
        TopToolRow.Paint(_vector, !animation);
        TopToolRow.Paint(_animation, animation);
        _animationMode = animation;
        ShowAnimationLayers(true); if (animation) _sourceOpen = true;
        _pageBar.IsEnabled = !animation;
        _canvas.SetEditingEnabled(!animation);
        _drawing.IsVisible = !animation;
        _canvasArea.ColumnDefinitions[0].Width = new GridLength(animation ? 0 : 52);
        foreach (var button in _toolbar.Children.OfType<Button>())
            button.IsEnabled = (string?)button.Content == "网格" || !animation;
        UpdateSourceView();
        UpdateSourceState();
        _timeline.IsVisible = _timelineSplit.IsVisible = animation; _body.RowDefinitions[1].Height = new GridLength(animation ? 6 : 0);
        _body.RowDefinitions[2].Height = animation ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        _body.RowDefinitions[0].Height = new GridLength(animation ? 2 : 1, GridUnitType.Star);
        if (animation) EnterAnimation();
    }

    private void ShowAnimationLayers(bool layers)
    {
        var rows = _leftLayout.RowDefinitions;
        rows[1].Height = _animationMode && layers ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        rows[2].Height = new GridLength(_animationMode ? 0 : 6);
        rows[3].Height = !_animationMode ? new GridLength(190) : layers ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        rows[1].MinHeight = _animationMode ? 0 : 80; rows[3].MinHeight = _animationMode ? 0 : 100;
        _leftMode.IsVisible = !_animationMode || !layers;
        _leftLayout.Children[2].IsVisible = !_animationMode;
        _leftLayout.Children[3].IsVisible = !_animationMode || layers;
        TopToolRow.Paint(_animationLayers, layers); TopToolRow.Paint(_animationLibrary, !layers);
    }
    private static void Place(Grid grid, Control child, int row, int column = 0)
    { Grid.SetRow(child, row); Grid.SetColumn(child, column); grid.Children.Add(child); }
    private static GridSplitter Split(GridResizeDirection direction) => new()
    { ResizeDirection = direction, ResizeBehavior = GridResizeBehavior.PreviousAndNext,
        ShowsPreview = true, Background = EditorTheme.Border };
    private static Border Frame(Control child) => new() { Child = child, Background = EditorTheme.PanelBg,
        BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(1) };
    private static Control Section(string title, Control body)
    {
        var grid = new Grid { RowDefinitions = new("26,*") };
        Place(grid, WorkspacePanelHeader.Create(title), 0);
        Place(grid, body, 1); return Frame(grid);
    }
    private static TextBlock Hint(string value) => new() { Text = value, FontSize = 12,
        Margin = new Thickness(6, 3), Foreground = EditorTheme.TextSub, TextWrapping = TextWrapping.Wrap };
    private static void StyleButton(Button button) => TopToolRow.StyleButton(button);
}