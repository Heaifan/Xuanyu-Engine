using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorProjectAssetPicker
{
    private readonly string _root;
    private readonly string[] _paths;
    private readonly string _kind, _icon;
    private readonly TreeView _folders = new() { MinHeight = 240, MaxHeight = 340 };
    private readonly ListBox _assets = new() { MinHeight = 240, MaxHeight = 340 };
    private readonly TextBox _search = new() { PlaceholderText = "搜索名称、路径…" };
    private readonly TextBlock _location = new() { Foreground = EditorTheme.TextSub };
    private readonly TextBlock _preview = new() { Foreground = EditorTheme.TextSub, TextTrimming = TextTrimming.CharacterEllipsis };
    internal Control View { get; }
    internal Action? Confirm { get; set; }
    internal string? SelectedPath => (_assets.SelectedItem as ListBoxItem)?.Tag as string;

    internal EditorProjectAssetPicker(string root, string[] paths, string kind, string icon)
    {
        _root = root; _paths = paths; _kind = kind; _icon = icon;
        BuildFolders();
        var left = new StackPanel { Spacing = 5, Children = { new TextBlock { Text = "资源目录" }, _folders } };
        var right = new StackPanel { Spacing = 5, Children = { _location, _assets } };
        var columns = new Grid { ColumnDefinitions = new("160,*"), ColumnSpacing = 10, Children = { left, right } };
        Grid.SetColumn(right, 1);
        View = new StackPanel { Spacing = 8, Children = { _search, columns, _preview } };
        _folders.SelectionChanged += (_, _) => Refresh();
        _search.TextChanged += (_, _) => Refresh();
        _assets.SelectionChanged += (_, _) => RefreshPreview();
        Refresh();
    }

    private void Refresh()
    {
        string folder = (_folders.SelectedItem as TreeViewItem)?.Tag as string ?? "";
        string query = _search.Text?.Trim() ?? "";
        _assets.Items.Clear();
        foreach (string path in _paths.OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            string relative = Path.GetRelativePath(_root, path);
            string directory = Path.GetDirectoryName(relative) ?? "";
            if (query.Length == 0 && folder.Length != 0 && directory != folder) continue;
            if (!relative.Contains(query, StringComparison.OrdinalIgnoreCase)) continue;
            _assets.Items.Add(AssetRow(path, relative));
        }
        _location.Text = (query.Length > 0 ? "搜索结果" : folder.Length == 0 ? "当前项目" : folder) + $" · {_assets.Items.Count} 项";
        RefreshPreview();
    }

    private void RefreshPreview()
    {
        _preview.Text = SelectedPath is { } path ? Path.GetRelativePath(_root, path) : "请选择资源";
        ToolTip.SetTip(_preview, _preview.Text);
    }

    private ListBoxItem AssetRow(string path, string relative)
    {
        var name = new TextBlock { Text = Path.GetFileNameWithoutExtension(path), TextTrimming = TextTrimming.CharacterEllipsis };
        var detail = new TextBlock { Text = relative, FontSize = 10, Foreground = EditorTheme.TextSub, TextTrimming = TextTrimming.CharacterEllipsis };
        var labels = new StackPanel { Spacing = 2, Children = { name, detail } };
        var row = new Grid { ColumnDefinitions = new("18,*,Auto"), ColumnSpacing = 6, Children = { LeftSvgIcon.Create(_icon, 14), labels } };
        Grid.SetColumn(labels, 1);
        var type = new TextBlock { Text = _kind, Foreground = EditorTheme.TextSub, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(type, 2); row.Children.Add(type);
        var item = new ListBoxItem { Content = row, Tag = path, Padding = new Thickness(6, 4), HorizontalContentAlignment = HorizontalAlignment.Stretch };
        ToolTip.SetTip(item, relative);
        item.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        {
            if (e.ClickCount != 2 || !e.GetCurrentPoint(item).Properties.IsLeftButtonPressed) return;
            _assets.SelectedItem = item; e.Handled = true; Dispatcher.UIThread.Post(() => Confirm?.Invoke());
        }, RoutingStrategies.Tunnel, true);
        return item;
    }
}
