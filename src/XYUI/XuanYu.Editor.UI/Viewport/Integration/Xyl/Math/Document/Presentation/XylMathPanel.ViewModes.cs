using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private Grid _mathCenter = null!;
    private Control _mathSourceView = null!, _mathInspectorView = null!;
    private readonly Button[] _mathViewButtons = new Button[3];
    private bool _previewCollapsed, _mathInspectorCollapsed;
    private int _mathViewMode;
    private const double PreviewMinHeight = 144, PreviewDefaultHeight = 160;
    private double _mathRightWidth = 240, _previewHeight = PreviewDefaultHeight;
    private Control BuildMathViewModes()
    {
        var modes = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs };
        string[] names = ["GUI", "双栏", "源码"];
        for (int i = 0; i < names.Length; i++)
        {
            int mode = i; var button = XylWorkspaceVisuals.ModeButton(names[i], () => Run(() => SetMathView(mode)));
            _mathViewButtons[i] = button; modes.Children.Add(button);
        }
        modes.Children.Add(XylWorkspaceVisuals.ModeButton("检查器", () => Run(ToggleMathInspector)));
        modes.Children.Add(XylWorkspaceVisuals.ModeButton("预览", () => Run(TogglePreview))); return modes;
    }
    private void SetMathView(int mode)
    {
        if (!_mathInspectorCollapsed && ColumnDefinitions[4].ActualWidth >= 220)
            _mathRightWidth = ColumnDefinitions[4].ActualWidth;
        _mathViewMode = mode;
        XylWorkspaceVisuals.ApplyEditorLayout(this, mode, !_mathInspectorCollapsed, _mathRightWidth);
        for (int i = 0; i < _mathViewButtons.Length; i++) TopToolRow.Paint(_mathViewButtons[i], i == mode);
    }
    private void ToggleMathInspector()
    {
        if (!_mathInspectorCollapsed && ColumnDefinitions[4].ActualWidth >= 220)
            _mathRightWidth = ColumnDefinitions[4].ActualWidth;
        _mathInspectorCollapsed = !_mathInspectorCollapsed;
        SetMathView(_mathViewMode);
    }
    private void TogglePreview()
    {
        if (!_previewCollapsed && _mathCenter.RowDefinitions[2].ActualHeight >= PreviewMinHeight)
            _previewHeight = _mathCenter.RowDefinitions[2].ActualHeight;
        _previewCollapsed = !_previewCollapsed;
        _mathCenter.RowDefinitions[2].MinHeight = _previewCollapsed ? 0 : PreviewMinHeight;
        _mathCenter.RowDefinitions[2].Height = new GridLength(_previewCollapsed ? 0 : _previewHeight);
        _mathCenter.RowDefinitions[1].Height = new GridLength(_previewCollapsed ? 0 : 6);
        _mathCenter.Children[1].IsVisible = _mathCenter.Children[2].IsVisible = !_previewCollapsed;
    }
}