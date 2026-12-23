using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private Grid _workspaceColumns = null!;
    private Control BuildWorkspaceToolbar()
    {
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        string[] names = ["对象", "模型", "实验"];
        string[] glyphs = ["M2 2 H14 V14 H2 Z M2 6 H14 M6 6 V14", "M2 14 L8 2 L14 14 M5 9 H11", "M3 2 V14 H14 M5 11 V8 M9 11 V5 M13 11 V2"];
        for (int i = 0; i < names.Length; i++)
        {
            int index = i; var button = new Button(); EditorToolStyles.Configure(button, names[i], glyphs[i]);
            button.Click += (_, _) => SwitchWorkspace(index); _tabs[i] = button; bar.Children.Add(button);
        }
        bar.Children.Add(EditorContainerLayout.Divider()); bar.Children.Add(_workspaceTools);
        return bar;
    }
    private void UpdateWorkspaceColumns()
    {
        var objects = _experimentObjectCopy ?? _objectPanel;
        _workspaceColumns.Children[0].IsVisible = _workspaceColumns.Children[1].IsVisible = true;
        _workspaceColumns.ColumnDefinitions[0].MinWidth = 150;
        _workspaceColumns.ColumnDefinitions[0].Width = new GridLength(objects.LeftWidth);
        _workspaceColumns.ColumnDefinitions[1].Width = new GridLength(6);
    }
    private void CaptureWorkspaceWidths()
    {
        var objects = _experimentObjectCopy ?? _objectPanel;
        if (IsVisible && _workspaceColumns.ColumnDefinitions[0].ActualWidth >= 150)
            objects.LeftWidth = _workspaceColumns.ColumnDefinitions[0].ActualWidth;
        if (_mode == 0) objects.CaptureRightWidth();
    }
}