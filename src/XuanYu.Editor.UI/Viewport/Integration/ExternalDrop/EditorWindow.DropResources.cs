using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

public sealed partial class EditorWindow
{
    private void ImportDroppedJson(ProjectResources resources, string[] paths, DragEventArgs e)
    {
        var dock = _leftPanel.ResourceDock;
        bool onDock = dock.IsEffectivelyVisible && new Rect(dock.Bounds.Size).Contains(e.GetPosition(dock));
        if (!onDock) throw new InvalidOperationException("普通 JSON 不是 XYS 资源；请拖到项目资源管理器。");
        string directory = _leftPanel.ProjectPanel.DropDirectory;
        string? target = null;
        try
        {
            foreach (string path in paths) target = resources.ImportLooseJson(path, directory);
        }
        finally { _leftPanel.ProjectPanel.RefreshToolTree(target); }
    }
    private void ShowDropError(string message)
    {
        CenteredEditorDialog dialog = null!;
        var ok = EditorDialogChrome.ActionButton("确定", () => dialog.Hide());
        dialog = new CenteredEditorDialog { Title = "文件拖入失败", Content = new TextBlock
            { Text = message, MaxWidth = 420, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
            Footer = EditorDialogChrome.Actions(ok) };
        dialog.ShowAt(this);
    }
}