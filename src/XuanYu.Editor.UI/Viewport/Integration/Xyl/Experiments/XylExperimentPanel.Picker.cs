using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private void Pick(bool model)
    {
        var resources = _resources ?? throw new InvalidOperationException("请先打开项目。");
        var commands = _commands ?? throw new InvalidOperationException("资源浏览器未接入。");
        var paths = (model ? resources.XylModelFiles() : resources.XylObjectFiles()).ToArray();
        string rootPath = resources.Project.RootPath;
        var tree = new TreeView { MinHeight = 220, MaxHeight = 360 };
        var search = new TextBox { PlaceholderText = model ? "搜索模型…" : "搜索对象…" };
        Action? confirmSelection = null;
        void Render()
        {
            tree.Items.Clear();
            var root = new TreeViewItem { Header = EditorNativeTreeLayout.Caption(Path.GetFileName(Path.TrimEndingDirectorySeparator(rootPath)), true), IsExpanded = true };
            tree.Items.Add(root);
            var folders = new Dictionary<string, TreeViewItem>(StringComparer.Ordinal) { [""] = root };
            string query = search.Text?.Trim() ?? "";
            foreach (var path in paths.OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            {
                string relative = Path.GetRelativePath(rootPath, path);
                if (!relative.Contains(query, StringComparison.OrdinalIgnoreCase)) continue;
                var folder = PickerFolder(root, folders, Path.GetDirectoryName(relative) ?? "");
                var leaf = new TreeViewItem { Header = PickerHeader(Path.GetFileNameWithoutExtension(path), model ? "Types/code" : "Types/xyl-object"), Tag = path };
                leaf.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
                {
                    if (e.ClickCount != 2 || !e.GetCurrentPoint(leaf).Properties.IsLeftButtonPressed) return;
                    tree.SelectedItem = leaf; e.Handled = true; Dispatcher.UIThread.Post(() => confirmSelection?.Invoke());
                }, RoutingStrategies.Tunnel, true);
                folder.Items.Add(leaf);
            }
            StylePickerTree(root, 0, [], true);
        }
        search.TextChanged += (_, _) => Render(); Render();
        var body = new StackPanel { Spacing = 6, Children = { search, tree } };
        commands.ShowPrompt(model ? "选择模型" : "选择对象", "当前项目资源 · 双击资产或选择后点击添加", body, "添加", () =>
        {
            if (tree.SelectedItem is not TreeViewItem { Tag: string path }) throw new InvalidOperationException("请选择资源文件。");
            AddMaterial(path, model);
        }, this, maxWidth: 480, bindConfirm: action => confirmSelection = action);
    }

    private static TreeViewItem PickerFolder(TreeViewItem root, Dictionary<string, TreeViewItem> folders, string path)
    {
        if (folders.TryGetValue(path, out var existing)) return existing;
        var parent = PickerFolder(root, folders, Path.GetDirectoryName(path) ?? "");
        var branch = new TreeViewItem { Header = EditorNativeTreeLayout.Caption(Path.GetFileName(path), false), IsExpanded = true };
        parent.Items.Add(branch); folders.Add(path, branch); return branch;
    }

    private static void StylePickerTree(TreeViewItem item, int depth, bool[] guides, bool last)
    {
        EditorNativeTreeLayout.Apply(item, depth, guides, last);
        bool[] next = depth == 0 ? [] : [..guides, !last];
        var children = item.Items.OfType<TreeViewItem>().ToArray();
        for (int i = 0; i < children.Length; i++) StylePickerTree(children[i], depth + 1, next, i == children.Length - 1);
    }

    private static Control PickerHeader(string name, string icon) => new StackPanel
    { Orientation = Orientation.Horizontal, Spacing = 5, Children = { LeftSvgIcon.Create(icon, 14), Label(name) } };
}