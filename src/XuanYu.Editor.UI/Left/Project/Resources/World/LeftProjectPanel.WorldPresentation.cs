using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private void BindSceneHeader(Control header, ProjectFileNode node, bool active)
    {
        if (node.Kind != ProjectResourceKind.Scene) return;
        if (active && header is Grid grid && grid.Children.OfType<TextBlock>().FirstOrDefault() is { } title)
        { title.Text = SceneNodeTitle(node.Name); title.Foreground = EditorTheme.Accent; }
        if (_nodes.TryGetValue(node.Path, out var item)) item.ContextMenu = BuildResourceMenu(node);
        header.DoubleTapped += async (_, e) =>
        {
            e.Handled = true;
            if (!_wb.IsSimulating) await RunAsync(() => OpenSceneResourceAsync(node));
        };
    }

    private string SceneNodeTitle(string name) => name + (_wb.ProjectSceneDirty ? " *" : "") + " · 已加载";

    private void UpdateWorldSceneTitle()
    {
        if (!_worldTree || _wb.ActiveScenePath is not { } path || !_nodes.TryGetValue(path, out var row)) return;
        if (row.Header is Grid grid && grid.Children.OfType<TextBlock>().FirstOrDefault() is { } title)
            title.Text = SceneNodeTitle(Path.GetFileName(path));
    }
}
