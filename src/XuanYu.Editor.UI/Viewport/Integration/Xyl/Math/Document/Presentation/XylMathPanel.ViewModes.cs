using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private Grid _mathCenter = null!;
    private ContentControl _mathRight = null!;
    private Control _mathSourceView = null!, _mathInspectorView = null!;
    private readonly Button[] _mathViewButtons = new Button[3];
    private bool _previewCollapsed;
    private Control BuildMathViewModes()
    {
        var modes = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3 };
        string[] names = ["GUI", "双栏", "源码"];
        for (int i = 0; i < names.Length; i++)
        {
            int mode = i; var button = GraphButton(names[i], () => SetMathView(mode));
            _mathViewButtons[i] = button; modes.Children.Add(button);
        }
        modes.Children.Add(GraphButton("折叠 / 展开预览", TogglePreview)); return modes;
    }
    private void SetMathView(int mode)
    {
        bool sourceOnly = mode == 2;
        Children[0].IsVisible = Children[1].IsVisible = !sourceOnly;
        ColumnDefinitions[0].MinWidth = sourceOnly ? 0 : 260;
        ColumnDefinitions[0].Width = sourceOnly ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        ColumnDefinitions[1].Width = new GridLength(sourceOnly ? 0 : 6);
        ColumnDefinitions[2].Width = sourceOnly ? new GridLength(1, GridUnitType.Star) : new GridLength(300);
        _mathRight.Content = null;
        _mathCenter.Children.Remove(_mathInspectorView);
        if (mode == 1)
        {
            _mathInspectorView.MaxHeight = 190; Grid.SetRow(_mathInspectorView, 3);
            _mathCenter.Children.Add(_mathInspectorView);
        }
        else _mathInspectorView.MaxHeight = double.PositiveInfinity;
        _mathRight.Content = mode == 0 ? _mathInspectorView : _mathSourceView;
        for (int i = 0; i < _mathViewButtons.Length; i++) TopToolRow.Paint(_mathViewButtons[i], i == mode);
        UpdateMathInspector();
    }
    private void TogglePreview()
    {
        _previewCollapsed = !_previewCollapsed;
        _mathCenter.RowDefinitions[2].MinHeight = _previewCollapsed ? 0 : 84;
        _mathCenter.RowDefinitions[2].Height = new GridLength(_previewCollapsed ? 0 : 112);
        _mathCenter.RowDefinitions[1].Height = new GridLength(_previewCollapsed ? 0 : 6);
        _mathCenter.Children[1].IsVisible = _mathCenter.Children[2].IsVisible = !_previewCollapsed;
    }
}