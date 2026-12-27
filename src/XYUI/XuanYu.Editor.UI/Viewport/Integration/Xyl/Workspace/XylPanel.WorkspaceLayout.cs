using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private Grid _workspaceColumns = null!;
    private Control BuildWorkspaceToolbar()
    {
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs, VerticalAlignment = VerticalAlignment.Center };
        string[] names = ["对象", "模型", "实验"];
        string[] glyphs = [EditorIconPaths.ObjectWorkspace, EditorIconPaths.MathModel, EditorIconPaths.ExperimentWorkspace];
        for (int i = 0; i < names.Length; i++)
        {
            int index = i; var button = new Button(); EditorToolStyles.Configure(button, names[i], glyphs[i], toolbar: true);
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
