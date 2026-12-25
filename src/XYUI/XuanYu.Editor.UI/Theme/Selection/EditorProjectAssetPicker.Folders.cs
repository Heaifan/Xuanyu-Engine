using Avalonia.Controls;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorProjectAssetPicker
{
    private void BuildFolders()
    {
        var root = new TreeViewItem { Header = EditorNativeTreeLayout.Caption("当前项目", true), Tag = "", IsExpanded = true };
        _folders.Items.Add(root);
        var folders = new Dictionary<string, TreeViewItem>(StringComparer.Ordinal) { [""] = root };
        foreach (string path in _paths.OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            AddFolder(folders, Path.GetDirectoryName(Path.GetRelativePath(_root, path)) ?? "");
        StyleTree(root, 0, [], true);
        _folders.SelectedItem = root;
    }

    private static TreeViewItem AddFolder(Dictionary<string, TreeViewItem> folders, string path)
    {
        if (folders.TryGetValue(path, out var existing)) return existing;
        var parent = AddFolder(folders, Path.GetDirectoryName(path) ?? "");
        var branch = new TreeViewItem { Header = EditorNativeTreeLayout.Caption(Path.GetFileName(path), false), Tag = path, IsExpanded = true };
        parent.Items.Add(branch); folders.Add(path, branch); return branch;
    }

    private static void StyleTree(TreeViewItem item, int depth, bool[] guides, bool last)
    {
        EditorNativeTreeLayout.Apply(item, depth, guides, last);
        bool[] next = depth == 0 ? [] : [..guides, !last];
        var children = item.Items.OfType<TreeViewItem>().ToArray();
        for (int i = 0; i < children.Length; i++) StyleTree(children[i], depth + 1, next, i == children.Length - 1);
    }
}
