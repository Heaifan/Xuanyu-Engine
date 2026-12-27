using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private Grid _workspaceColumns = null!;
    private Control BuildWorkspaceToolbar()
    {
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        string[] names = ["对象", "模型", "实验"];
        string[] glyphs = ["M3 3H21V21H3Z M3 9H21 M9 9V21", "M3 3H9V9H3Z M3 15H9V21H3Z M15 9H21V15H15Z M9 6H12V18H9 M12 12H15", "M3 3V21H21 M7 17V12 M13 17V8 M19 17V4"];
        for (int i = 0; i < names.Length; i++)
        {
            int index = i; var button = new Button(); EditorToolStyles.Configure(button, names[i], glyphs[i]);
            button.VerticalAlignment = VerticalAlignment.Center;
            button.Click += (_, _) => SwitchWorkspace(index); _tabs[i] = button; bar.Children.Add(button);
        }
        bar.Children.Add(EditorContainerLayout.Divider()); bar.Children.Add(_workspaceTools);
        return bar;
    }
    private void UpdateWorkspaceColumns()
    {
        var objects = _experimentObjectCopy ?? _objectPanel;
        _workspaceColumns.Children[0].IsVisible = _workspaceColumns.Children[1].IsVisible = true;
        _workspaceColumns.ColumnDefinitions[0].Width = new GridLength(objects.LeftWidth);
        _workspaceColumns.ColumnDefinitions[1].Width = new GridLength(6);
    }
    private void CaptureWorkspaceWidths()
    {
        var objects = _experimentObjectCopy ?? _objectPanel;
        if (IsVisible && _workspaceColumns.ColumnDefinitions[0].ActualWidth >= 180)
            objects.LeftWidth = _workspaceColumns.ColumnDefinitions[0].ActualWidth;
        if (_mode == 0) objects.CaptureRightWidth();
    }
}
