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
        FolderSystem?[] systems = [null, FolderSystem.Xys, FolderSystem.Xyl, FolderSystem.Xyr, FolderSystem.Xyv];
        var binding = new ComboBox { ItemsSource = new[] { "继承父目录", "XYS", "XYL", "XYR", "XYV" }, SelectedIndex = 0 };
        EditorSelectionStyles.ApplyCombo(binding);
        var input = new StackPanel { Spacing = 6, Children = {
            new TextBlock { Text = "文件夹名称" }, name,
            new TextBlock { Text = "系统绑定" }, binding } };
        ShowPrompt("新建文件夹", $"位置：{Path.GetRelativePath(resources.Project.RootPath, parent)}", input, "创建", () =>
        {
            var system = systems[binding.SelectedIndex];
            string path = resources.CreateDirectory(parent, name.Text ?? "");
            if (system is not null) resources.SetFolderBinding(path, system);
            _wb.Log.Write($"[XYA/目录] 已创建：{path}");
            ShowProjectTree(resources.Project, true);
            RevealOperationResult(path);
        });
        return Task.CompletedTask;
    }
    private Task EditFolderBindingAsync(ProjectFileNode node)
    {
        var resources = RequireResources();
        FolderSystem?[] systems = [null, FolderSystem.Xys, FolderSystem.Xyl, FolderSystem.Xyr, FolderSystem.Xyv];
        var current = resources.ReadFolderBinding(node.Path);
        var effective = resources.ResolveFolderBinding(node.Path);
        var binding = new ComboBox { ItemsSource = new[] { "继承父目录", "XYS", "XYL", "XYR", "XYV" },
            SelectedIndex = Array.IndexOf(systems, current) };
        EditorSelectionStyles.ApplyCombo(binding);
        ShowPrompt("系统绑定", $"文件夹：{node.Name}\n当前生效：{effective?.ToString().ToUpperInvariant() ?? "无"}", binding, "保存", () =>
        {
            resources.SetFolderBinding(node.Path, systems[binding.SelectedIndex]);
            _wb.Log.Write($"[XYA/目录] 已更新系统绑定：{node.Path}");
            ShowProjectTree(resources.Project, true);
            RevealOperationResult(node.Path);
        });
        return Task.CompletedTask;
    }
}