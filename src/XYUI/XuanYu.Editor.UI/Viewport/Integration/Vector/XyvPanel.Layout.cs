using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly Grid _leftLayout = new() { RowDefinitions = new("0,*") };
    private readonly Grid _rightLayout = new() { RowDefinitions = new("220,6,*") };
    private Control _rightLayers = null!, _rightLayersSplit = null!;
    private ColumnDefinition _inspectorColumn = null!;
    private GridLength _vectorInspectorWidth;
    private Control BuildLayout()
    {
        var root = new Grid { RowDefinitions = new($"*,{EditorContainerStyles.StatusHeight}") };
        var columns = new Grid { ColumnDefinitions = new("260,6,*,6,240") };
        columns.ColumnDefinitions[0].MinWidth = 180;
        columns.ColumnDefinitions[2].MinWidth = 320;
        _inspectorColumn = columns.ColumnDefinitions[4]; _inspectorColumn.MinWidth = 220;
        Place(_leftLayout, _rig, 0); Place(_leftLayout, _leftMode, 1);
        _rightLayers = BuildLayers(); _rightLayersSplit = Split(GridResizeDirection.Rows);
        Place(_rightLayout, _rightLayers, 0); Place(_rightLayout, _rightLayersSplit, 1);
        Place(_rightLayout, _rightMode, 2);
        Place(columns, _leftLayout, 0, 0); Place(columns, Split(GridResizeDirection.Columns), 0, 1);
        Place(columns, BuildCanvas(), 0, 2); Place(columns, Split(GridResizeDirection.Columns), 0, 3);
        Place(columns, _rightLayout, 0, 4);
        Place(_body, columns, 0); Place(_body, _timelineSplit, 1); Place(_body, _timeline, 2);
        Place(root, _body, 0); Place(root, BuildStatusBar(), 1);
        return root;
    }
    private Control BuildModeToolbar()
    {
        var modes = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs,
            VerticalAlignment = VerticalAlignment.Center };
        ConfigureTopButton(_vector, "矢量编辑", EditorIconPaths.VectorEdit);
        ConfigureTopButton(_animation, "动画编辑", EditorIconPaths.VectorAnimation);
        modes.Children.Add(_vector); modes.Children.Add(_animation);
        modes.Children.Add(EditorContainerLayout.Divider());
        modes.Children.Add(_toolbar); ConfigureVectorFocus(modes); return modes;
    }
    private void SetMode(bool animation)
    {
        ExpandSharedTimeline();
        if (animation && !_animationMode) { _vectorInspectorWidth = _inspectorColumn.Width; _inspectorColumn.Width = new GridLength(260); }
        if (_animationMode && !animation) { RememberAnimationLayout(); ExitAnimation(); _inspectorColumn.Width = _vectorInspectorWidth; }
        _leftMode.Content = (Control?)_graphicsDock ?? _library;
        _rig.IsVisible = animation; _leftLayout.RowDefinitions[0].Height = new GridLength(animation ? 28 : 0);
        _rightMode.Content = animation ? _rigProperties : _properties;
        TopToolRow.Paint(_vector, !animation); TopToolRow.Paint(_animation, animation);
        bool changed = _animationMode != animation;
        _animationMode = animation;
        if (changed) _libraryMotionChoice.SelectedIndex = animation ? 1 : 0;
        ShowAnimationLayers(true); if (animation) _sourceOpen = true;
        _canvas.SetEditingEnabled(!animation);
        _drawing.IsVisible = !animation;
        _canvasArea.ColumnDefinitions[0].Width = new GridLength(animation ? 0 : 46);
        RefreshTopSnap(); UpdateSourceView(); UpdateSourceState();
        _timeline.IsVisible = animation; RestoreAnimationLayout();
        _focusVector.IsVisible = _soloVector.IsVisible = !animation;
        if (animation) EnterAnimation(); else ApplyLayerFocus();
    }
    private GridLength _layerHeight = new(220);
    private void ShowAnimationLayers(bool layers)
    {
        bool show = !_animationMode || layers;
        var rows = _rightLayout.RowDefinitions;
        if (!show && _rightLayers.IsVisible) _layerHeight = rows[0].Height;
        rows[0].Height = show ? _layerHeight : new GridLength(0);
        rows[1].Height = new GridLength(show ? 6 : 0);
        _rightLayers.IsVisible = _rightLayersSplit.IsVisible = show;
        _leftMode.IsVisible = true;
        TopToolRow.Paint(_animationLayers, layers); TopToolRow.Paint(_animationLibrary, !layers);
    }
    private static void Place(Grid grid, Control child, int row, int column = 0)
    { Grid.SetRow(child, row); Grid.SetColumn(child, column); grid.Children.Add(child); }
    private static GridSplitter Split(GridResizeDirection direction) => new()
    { ResizeDirection = direction, ResizeBehavior = GridResizeBehavior.PreviousAndNext,
        ShowsPreview = true, Background = EditorTheme.Border };
    private static Border Frame(Control child) => EditorContainerLayout.Frame(child);
    private static Control Section(string title, Control body) => EditorContainerLayout.Section(title, body);
    private static TextBlock Hint(string value) => new() { Text = value, FontSize = 12,
        Margin = new Thickness(EditorSpacing.Sm, EditorSpacing.Micro), Foreground = EditorTheme.TextSub, TextWrapping = TextWrapping.Wrap };
    private static void StyleButton(Button button) => TopToolRow.StyleButton(button);
}
