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
    private ContentControl _rightContent = null!;
    private Control _inspectorView = null!, _sourceView = null!;
    private Control BuildRight()
    {
        _inspectorView = XylWorkspaceVisuals.Pane("属性检查器", "Types/xyl-object", EditorInspectorStyles.Scroll(_inspector), XylExperimentPalette.Object);
        _sourceView = XylWorkspaceVisuals.Pane("JSON 源码 · 对象集合", "Types/code", BuildObjectSource(), XylExperimentPalette.Object);
        _rightContent = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch };
        return _rightContent;
    }
    internal int ViewMode => _viewMode;
    private void SetViewMode(int mode)
    {
        if (!_restoring) BeforeViewChanged?.Invoke();
        _viewMode = mode;
        bool sourceOnly = mode == 2;
        Children[0].IsVisible = Children[1].IsVisible = !sourceOnly;
        ColumnDefinitions[0].MinWidth = sourceOnly ? 0 : 340;
        ColumnDefinitions[0].Width = sourceOnly ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        ColumnDefinitions[1].Width = new GridLength(sourceOnly ? 0 : 6);
        ColumnDefinitions[2].Width = sourceOnly ? new GridLength(1, GridUnitType.Star) : new GridLength(_rightWidth);
        _rightContent.Content = mode == 0 ? _inspectorView : _sourceView;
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