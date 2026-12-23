using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel
{
    private readonly TextBox _json = new() { AcceptsReturn = true, AcceptsTab = true, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _jsonState = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _jsonPosition = new();

    private int _viewMode = 1;
    private double _rightWidth = 330;
    private Control _inspectorView = null!, _sourceView = null!;
    private Grid _editorArea = null!;
    private GridSplitter _sourceSplit = null!;
    private Control BuildRight()
    {
        _inspectorView = XylWorkspaceVisuals.Pane("属性检查器", "Types/xyl-object", EditorInspectorStyles.Scroll(_inspector), XylExperimentPalette.Object);
        return _inspectorView;
    }
    private Control BuildEditorArea(Control table)
    {
        _editorArea = new Grid { ColumnDefinitions = new("*") };
        _sourceView = XylWorkspaceVisuals.Pane("JSON 源码 · 对象集合", "Types/code", BuildObjectSource(), XylExperimentPalette.Object);
        _sourceSplit = new GridSplitter { ResizeDirection = GridResizeDirection.Columns,
            ResizeBehavior = GridResizeBehavior.PreviousAndNext, ShowsPreview = true, Background = EditorTheme.Border };
        _editorArea.Children.Add(table);
        return _editorArea;
    }
    internal int ViewMode => _viewMode;
    private void SetViewMode(int mode)
    {
        if (!_restoring) BeforeViewChanged?.Invoke();
        _viewMode = mode;
        ColumnDefinitions[2].Width = new GridLength(_rightWidth);
        _editorArea.Children[0].IsVisible = mode != 2;
        _sourceSplit.IsVisible = mode != 0;
        _sourceView.IsVisible = mode != 0;
        ColumnDefinitions[0].Width = mode == 2 ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        ColumnDefinitions[1].Width = new GridLength(mode == 2 ? 0 : 6);
        Children[3].IsVisible = mode != 2;
        ColumnDefinitions[3].Width = new GridLength(mode != 0 ? 6 : 0);
        ColumnDefinitions[4].Width = mode == 0 ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        for (int i = 0; i < _viewButtons.Length; i++) TopToolRow.Paint(_viewButtons[i], i == mode);
        ViewChanged?.Invoke();
    }
    private Control BuildObjectSource()
    {
        var source = new EditorJsonSourceView(_json, _jsonState, _jsonPosition, "对象集合",
            () => Run(() => { ApplyObjectSource(); RequireObjectClean(); SyncObjectSource(); }), SyncObjectSource, _status);
        WireObjectSource();
        return source;
    }
}