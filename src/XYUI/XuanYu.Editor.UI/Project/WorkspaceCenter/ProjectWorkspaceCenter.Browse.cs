using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class ProjectWorkspaceCenter
{
    private Control Overview(XyaProject project, ProjectFileNode root)
    {
        var panel = new StackPanel { Spacing = 8 };
        var title = Heading(project.Manifest.Name, 20); title.TextAlignment = TextAlignment.Left; title.FontWeight = FontWeight.Normal;
        panel.Children.Add(title);
        panel.Children.Add(Detail(project.RootPath));
        panel.Children.Add(new Border { Background = EditorTheme.PanelHeaderBg, Padding = new Thickness(8),
            CornerRadius = EditorControlStyles.Radius, Child = new TextBlock {
                Text = $"{root.FileCount} 个文件     {root.DirectoryCount - 1} 个目录     {SizeText(root.Bytes)}",
                FontSize = 13, TextWrapping = TextWrapping.Wrap } });
        panel.Children.Add(Detail("文件数量不含身份元数据 · 容量含身份文件，不含 .git 与链接入口"));
        panel.Children.Add(new Border { Height = 1, Background = EditorTheme.Border });
        panel.Children.Add(Browser(root));
        return panel;
    }

    private Control DirectoryView(ProjectFileNode root, ProjectFileNode node) => new StackPanel
    { Spacing = 8, Children = { Breadcrumb(root, node), Browser(node) } };

    private bool _wholeProject = true;
    private bool _includeSubdirectories = true;
    private ProjectResourceKind? _browseKind;
    private static readonly ProjectResourceKind[] SearchKinds = Enum.GetValues<ProjectResourceKind>()
        .Where(kind => kind != ProjectResourceKind.IdentityMetadata).ToArray();

    private Control Browser(ProjectFileNode node)
    {
        if (_browsePath != node.Path) { _browsePath = node.Path; _browseQuery = ""; _browseKind = null; _motionIndex = 0; }
        var root = _commands.Snapshot!;
        var panel = new StackPanel { Spacing = 6 };
        _activeBrowser = panel;
        var search = new TextBox { PlaceholderText = "搜索资源（不区分大小写）", Text = _browseQuery };
        var scope = new ComboBox { ItemsSource = new[] { "整个项目", "当前目录及子目录" }, SelectedIndex = _wholeProject ? 0 : 1 };
        var kinds = new ComboBox { ItemsSource = new[] { "全部类型" }.Concat(SearchKinds.Select(ProjectResourceTypes.Label)).ToArray(),
            SelectedIndex = _browseKind is { } kind ? Array.IndexOf(SearchKinds, kind) + 1 : 0 };
        var motion = new ComboBox { ItemsSource = new[] { "不限动静", "静态图形", "动画资产" }, SelectedIndex = _motionIndex };
        ToolTip.SetTip(motion, "静态或动画筛选仅匹配项目 Graphics 中的 SVG；与资源类型共同生效。");
        var recursive = new CheckBox { Content = "包含子目录", IsChecked = _includeSubdirectories,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
        ToolTip.SetTip(recursive, "浏览时显示下级文件；搜索范围由范围下拉框控制。");
        var bar = new Grid { ColumnDefinitions = new("*,Auto,Auto"), ColumnSpacing = 4 };
        bar.Children.Add(search);
        var tiles = ViewButton(true, "缩略图", "M1 1H6V6H1Z M9 1H14V6H9Z M1 9H6V14H1Z M9 9H14V14H9Z");
        var list = ViewButton(false, "列表", "M1 3H3 M5 3H15 M1 8H3 M5 8H15 M1 13H3 M5 13H15");
        Grid.SetColumn(tiles, 1); bar.Children.Add(tiles); Grid.SetColumn(list, 2); bar.Children.Add(list);
        panel.Children.Add(bar);
        panel.Children.Add(new WrapPanel { Orientation = Orientation.Horizontal, Children = { scope, kinds, motion, recursive } });
        var count = Detail(""); panel.Children.Add(count);
        Panel entries = _tiles ? new WrapPanel { Orientation = Orientation.Horizontal } : new StackPanel { Spacing = 2 };
        panel.Children.Add(entries);
        void Filter()
        {
            // TextChanged 可能在旧浏览器被替换或项目关闭后才由 Dispatcher 派发。
            if (!ReferenceEquals(_activeBrowser, panel) || !ReferenceEquals(_commands.Snapshot, root)) return;
            _browseQuery = search.Text ?? ""; _wholeProject = scope.SelectedIndex == 0;
            _browseKind = kinds.SelectedIndex > 0 ? SearchKinds[kinds.SelectedIndex - 1] : null;
            _motionIndex = motion.SelectedIndex;
            _includeSubdirectories = recursive.IsChecked == true;
            var kindFilter = _browseKind ?? (_motionIndex > 0 ? ProjectResourceKind.Vector : (ProjectResourceKind?)null);
            bool searching = _browseQuery.Trim().Length != 0 || kindFilter is not null;
            var rows = FilterGraphicMotion(ProjectResourceSearch.Browse(root, node, _browseQuery, _wholeProject, kindFilter, _includeSubdirectories));
            entries.Children.Clear();
            foreach (var image in _images) image.Dispose(); _images.Clear();
            foreach (var row in rows)
                entries.Children.Add(Entry(row, searching || (_includeSubdirectories && !row.IsDirectory)));
            string where = searching && _wholeProject ? "整个项目" : searching || _includeSubdirectories
                ? "当前目录及子目录" : "当前目录";
            count.Text = $"{rows.Count} 项 · {where}";
            if (rows.Count == 0) entries.Children.Add(Detail(searching ? "未找到匹配资源" : "此目录为空"));
        }
        search.TextChanged += (_, _) => Filter(); scope.SelectionChanged += (_, _) => Filter();
        kinds.SelectionChanged += (_, _) => Filter(); motion.SelectionChanged += (_, _) => Filter();
        recursive.IsCheckedChanged += (_, _) => Filter();
        Filter();
        return panel;
    }
}