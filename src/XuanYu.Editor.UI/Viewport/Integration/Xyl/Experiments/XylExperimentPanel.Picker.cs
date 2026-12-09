using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private void Pick(bool model)
    {
        var resources = _resources ?? throw new InvalidOperationException("请先打开项目。");
        var commands = _commands ?? throw new InvalidOperationException("资源浏览器未接入。");
        var paths = model ? resources.XylModelFiles() : resources.XylObjectFiles();
        var tree = new TreeView { MinHeight = 220, MaxHeight = 360 };
        var folders = new Dictionary<string, TreeViewItem>(StringComparer.OrdinalIgnoreCase);
        foreach (string path in paths.OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            string folder = Path.GetDirectoryName(path) ?? "";
            var branch = Folder(tree, folders, folder);
            branch.Items.Add(new TreeViewItem { Header = Path.GetFileNameWithoutExtension(path), Tag = path });
        }
        commands.ShowPrompt(model ? "选择模型" : "选择对象", "选择当前项目中的原始资产", tree, "添加", () =>
        {
            if (tree.SelectedItem is not TreeViewItem { Tag: string path }) throw new InvalidOperationException("请选择资源文件。");
            AddMaterial(path, model);
        }, this);
    }
    private static TreeViewItem Folder(TreeView tree, Dictionary<string, TreeViewItem> folders, string path)
    {
        if (folders.TryGetValue(path, out var existing)) return existing;
        string? parent = path.Length == 0 ? null : Path.GetDirectoryName(path);
        string name = Path.GetFileName(path);
        var branch = new TreeViewItem { Header = name.Length == 0 ? (path.Length == 0 ? "项目资源" : path) : name, IsExpanded = true };
        folders.Add(path, branch);
        if (string.IsNullOrEmpty(parent) || parent == path) tree.Items.Add(branch);
        else Folder(tree, folders, parent).Items.Add(branch);
        return branch;
    }
}