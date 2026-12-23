using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Pages;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class ProjectWorkspaceCenter : Border
{
    private readonly Workbench _wb;
    private readonly LeftProjectPanel _commands;
    private bool _tiles = true;
    private string _browsePath = "", _browseQuery = "";
    private Control? _activeBrowser;
    private readonly List<Avalonia.Media.Imaging.Bitmap> _images = [];

    internal ProjectWorkspaceCenter(Workbench wb, LeftProjectPanel commands)
    {
        _wb = wb; _commands = commands;
        Background = EditorTheme.PanelBg;
        BorderBrush = EditorTheme.Border;
        BorderThickness = new Thickness(1);
        CornerRadius = EditorControlStyles.Radius;
        _commands.ResourceSelectionChanged += Refresh;
        Refresh();
    }

    private void Refresh()
    {
        _activeBrowser = null;
        Child = null;
        foreach (var image in _images) image.Dispose();
        _images.Clear();
        var project = _wb.Project.Current;
        var root = _commands.Snapshot;
        var node = _commands.SelectedNode ?? root;
        Control content = project is null ? Startup() : root is null || node is null ? Detail("资源读取失败，请刷新资源。") :
            ReferenceEquals(node, root) ? Overview(project, root) : node.IsDirectory ? DirectoryView(root, node) : FileView(root, node);
        bool graphic = project is not null && root is not null && node is { IsDirectory: false } &&
            ProjectPreviewData.Kind(node) is (ProjectPreviewKind.Vector or ProjectPreviewKind.Image);
        // 图形页必须在有限高度内布局，普通资源页仍可纵向滚动。
        if (graphic)
            Child = new Border { Child = content, Padding = new Thickness(12), ClipToBounds = true };
        else
        {
            var scroll = new ScrollViewer { Content = content, Padding = new Thickness(12),
                Background = Brushes.Transparent };
            if (project is not null && node is { IsDirectory: true })
                scroll.ContextRequested += (_, e) => _commands.OpenBrowserBlankMenu(scroll, e, node);
            Child = scroll;
        }
    }

    private Control Breadcrumb(ProjectFileNode root, ProjectFileNode node)
    {
        var row = new WrapPanel { Orientation = Orientation.Horizontal };
        var parents = root.Descendants().Prepend(root).ToDictionary(item => item.Path,
            OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        var chain = new Stack<ProjectFileNode>();
        for (ProjectFileNode? current = node; current is not null;)
        {
            chain.Push(current);
            if (ReferenceEquals(current, root)) break;
            string? parent = Path.GetDirectoryName(current.Path);
            current = parent is not null && parents.TryGetValue(parent, out var value) ? value : null;
        }
        foreach (var part in chain)
        {
            var button = new Button { Content = part.Name, Background = Brushes.Transparent, BorderBrush = Brushes.Transparent };
            EditorControlStyles.ApplyButton(button);
            button.Height = 24;
            button.Click += (_, _) => _commands.SelectResource(part);
            row.Children.Add(button);
            if (!ReferenceEquals(part, node)) row.Children.Add(new TextBlock { Text = " / ", VerticalAlignment = VerticalAlignment.Center });
        }
        return row;
    }

    private static string SizeText(long bytes) => bytes < 1024 ? $"{bytes} B" : bytes < 1048576 ?
        $"{bytes / 1024d:0.0} KiB" : bytes < 1073741824 ? $"{bytes / 1048576d:0.0} MiB" : $"{bytes / 1073741824d:0.00} GiB";

    private static TextBlock Heading(string text, double size) => new()
    { Text = text, FontSize = size, FontWeight = FontWeight.SemiBold,
        TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap };

    private static TextBlock Detail(string text) => new()
    { Text = text, FontSize = 12, Foreground = EditorTheme.TextSub, TextWrapping = TextWrapping.Wrap };
}