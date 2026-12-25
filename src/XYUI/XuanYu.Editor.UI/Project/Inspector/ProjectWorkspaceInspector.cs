using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using XuanYu.Editor.Pages;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.UI.Right;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class ProjectWorkspaceInspector : Border
{
    private readonly Workbench _wb;
    private readonly LeftProjectPanel _commands;
    private readonly StackPanel _body = new() { Spacing = EditorSpacing.InspectorRowGap };
    private readonly TextBlock _header = WorkspacePanelHeader.CreateLabel("项目属性");

    internal ProjectWorkspaceInspector(Workbench wb, LeftProjectPanel commands)
    {
        _wb = wb; _commands = commands;
        Background = EditorTheme.PanelBg; BorderBrush = EditorTheme.Border;
        BorderThickness = new Thickness(1); CornerRadius = EditorControlStyles.Radius;
        var grid = new Grid { RowDefinitions = new("Auto,*") };
        var scroll = new ScrollViewer { Content = _body };
        grid.Children.Add(WorkspacePanelHeader.Create(_header)); Grid.SetRow(scroll, 1); grid.Children.Add(scroll);
        Child = grid; commands.ResourceSelectionChanged += Refresh; Refresh();
    }

    private void Refresh()
    {
        _body.Children.Clear();
        if (_wb.Project.Current is not { } project)
        {
            _header.Text = "项目属性"; _body.Children.Add(Note("尚未打开项目")); return;
        }
        var root = _commands.Snapshot; var node = _commands.SelectedNode ?? root;
        if (root is null || node is null)
        { _header.Text = "项目属性"; _body.Children.Add(Note("资源读取失败，请刷新。")); return; }
        bool isRoot = ReferenceEquals(root, node);
        _header.Text = isRoot ? "项目属性" : node.IsDirectory ? "目录属性" : "文件属性";
        _body.Children.Add(new TextBlock { Text = node.Name, FontWeight = FontWeight.SemiBold,
            FontFamily = EditorFontStyles.Ui, FontSize = EditorFontStyles.Title,
            Margin = new Thickness(8, 8, 8, 4), TextWrapping = TextWrapping.Wrap });
        var basic = new RightPropertyGroup("基本信息");
        basic.AddText("类型", isRoot ? "XYE 项目" : ProjectResourceTypes.Label(node.Kind));
        if (!node.IsDirectory) basic.AddText("格式", FileType(node));
        basic.AddText("名称", node.Name);
        basic.AddText("相对路径", isRoot ? "." : Path.GetRelativePath(root.Path, node.Path));
        basic.AddText("完整路径", node.Path);
        basic.AddText("文件大小", $"{node.Bytes:N0} B");
        _body.Children.Add(basic);
        if (node.IsDirectory)
        {
            if (!isRoot)
            {
                var binding = new RightPropertyGroup("系统绑定");
                binding.AddText("绑定方式", node.ExplicitFolderBinding?.ToString().ToUpperInvariant() ?? "继承父目录");
                binding.AddText("有效系统", _wb.Project.Resources!.ResolveFolderBinding(node.Path)?.ToString().ToUpperInvariant() ?? "未绑定");
                _body.Children.Add(binding);
            }
            var stats = new RightPropertyGroup("目录统计");
            stats.AddText("文件数量", node.FileCount.ToString());
            stats.AddText("子目录", (node.DirectoryCount - 1).ToString()); _body.Children.Add(stats);
        }
        if (isRoot)
        {
            var identity = new RightPropertyGroup("项目身份");
            identity.AddText("GUID", project.Manifest.Id.ToString("D"));
            identity.AddText("版本", project.Manifest.Version.ToString());
            identity.AddText("项目清单", ProjectContext.ManifestFileName); _body.Children.Add(identity);
        }
        else if (!node.IsDirectory)
        {
            if (ProjectResourceTypes.CanRegister(node.Kind)) AddIdentity(node);
            AddFileTimes(node);
            AddGraphicDetails(node);
        }
        AddReferences(node, isRoot);
    }

    private void AddFileTimes(ProjectFileNode node)
    {
        var group = new RightPropertyGroup("文件时间");
        try
        {
            var file = new FileInfo(node.Path);
            if (!file.Exists) { _body.Children.Add(Note("文件已不存在，请刷新。")); return; }
            group.AddText("创建", file.CreationTime.ToString("yyyy-MM-dd HH:mm:ss"));
            group.AddText("修改", file.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"));
            _body.Children.Add(group);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        { _body.Children.Add(Note(error.Message)); }
    }

    private static string FileType(ProjectFileNode node) => Path.GetExtension(node.Name) is { Length: > 0 } ext ? ext : "文件";
    private static TextBlock Note(string text) => new() { Text = text, FontFamily = EditorFontStyles.Ui,
        FontSize = EditorFontStyles.Secondary, Foreground = EditorTheme.TextSub,
        Margin = new Thickness(8), TextWrapping = TextWrapping.Wrap };
}
