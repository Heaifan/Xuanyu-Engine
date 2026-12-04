using Avalonia.Controls;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    internal Task NewFolderAsync() => RunAsync(() => CreateFolderAsync(null));

    private Task CreateFolderAsync(ProjectFileNode? target)
    {
        var resources = Context.Resources ?? throw new InvalidOperationException("请先打开项目。");
        var node = target ?? SelectedNode ?? Snapshot ?? throw new InvalidOperationException("请先刷新项目目录。");
        string parent = node.IsDirectory ? node.Path : Path.GetDirectoryName(node.Path)!;
        var name = new TextBox { Text = "新建文件夹" };
        ShowPrompt("新建文件夹", $"位置：{Path.GetRelativePath(resources.Project.RootPath, parent)}", name, "创建", () =>
        {
            string path = resources.CreateDirectory(parent, name.Text ?? "");
            _wb.Log.Write($"[XYA/目录] 已创建：{path}");
            ShowProjectTree(resources.Project);
            RevealOperationResult(path);
        });
        return Task.CompletedTask;
    }
}