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
    private readonly StackPanel _body = EditorInspectorStyles.CreateBody();
    private readonly TextBlock _header = WorkspacePanelHeader.CreateLabel("项目属性");

    internal ProjectWorkspaceInspector(Workbench wb, LeftProjectPanel commands)
    {
        _wb = wb; _commands = commands;
        Background = EditorTheme.PanelBg; BorderBrush = EditorTheme.Border;
        BorderThickness = new Thickness(1); CornerRadius = EditorControlStyles.Radius;
        var grid = new Grid { RowDefinitions = new("Auto,*") };
        var scroll = EditorInspectorStyles.Scroll(_body);
        grid.Children.Add(WorkspacePanelHeader.Create(_header)); Grid.SetRow(scroll, 1); grid.Children.Add(scroll);
        Child = grid; commands.ResourceSelectionChanged += Refresh; Refresh();
    }

    private void Refresh()
    {
        _body.Children.Clear();
        _body.Spacing = 0;
        if (_wb.Project.Current is not { } project)
        {
            _header.Text = "项目属性"; AddBody(Note("尚未打开项目")); return;
        }
        var root = _commands.Snapshot; var node = _commands.SelectedNode ?? root;
        if (root is null || node is null)
        { _header.Text = "项目属性"; AddBody(Note("资源读取失败，请刷新。")); return; }
        bool isRoot = ReferenceEquals(root, node);
        _header.Text = isRoot ? "项目属性" : node.IsDirectory ? "目录属性" : "文件属性";
        AddBody(new RightObjectHeader(node.Name, isRoot ? "XYE 项目" : ProjectResourceTypes.Label(node.Kind),
            LeftSvgIcon.Create(node.IsDirectory ? "Nodes/folder" : "Nodes/file", 16)));
        var basic = new RightPropertyGroup("基本信息");
        basic.AddText("类型", isRoot ? "XYE 项目" : ProjectResourceTypes.Label(node.Kind));
        if (!node.IsDirectory) basic.AddText("格式", FileType(node));
        basic.AddText("名称", node.Name);
        basic.AddText("相对路径", isRoot ? "." : Path.GetRelativePath(root.Path, node.Path));
        basic.AddText("完整路径", node.Path);
        basic.AddText("文件大小", $"{node.Bytes:N0} B");
        AddBody(basic);
        if (node.IsDirectory)
        {
            if (!isRoot)
            {
                var binding = new RightPropertyGroup("系统绑定");
                binding.AddText("绑定方式", node.ExplicitFolderBinding?.ToString().ToUpperInvariant() ?? "继承父目录");
                binding.AddText("有效系统", _wb.Project.Resources!.ResolveFolderBinding(node.Path)?.ToString().ToUpperInvariant() ?? "未绑定");
                AddBody(binding);
            }
            var stats = new RightPropertyGroup("目录统计");
            stats.AddText("文件数量", node.FileCount.ToString());
            stats.AddText("子目录", (node.DirectoryCount - 1).ToString()); AddBody(stats);
        }
        if (isRoot)
        {
            var identity = new RightPropertyGroup("项目身份");
            identity.AddText("GUID", project.Manifest.Id.ToString("D"));
            identity.AddText("版本", project.Manifest.Version.ToString());
            identity.AddText("项目清单", ProjectContext.ManifestFileName); AddBody(identity);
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
            if (!file.Exists) { AddBody(Note("文件已不存在，请刷新。")); return; }
            group.AddText("创建", file.CreationTime.ToString("yyyy-MM-dd HH:mm:ss"));
            group.AddText("修改", file.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"));
            AddBody(group);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        { AddBody(Note(error.Message)); }
    }

    private void AddBody(Control control)
    {
        if (control is RightPropertyGroup group)
            group.Margin = new Thickness(EditorSpacing.InspectorPadding, EditorInspectorStyles.GroupGap / 2);
        _body.Children.Add(control);
    }

    private static string FileType(ProjectFileNode node) => Path.GetExtension(node.Name) is { Length: > 0 } ext ? ext : "文件";
    private static TextBlock Note(string text) => new() { Text = text, FontFamily = EditorFontStyles.Ui,
        FontSize = EditorFontStyles.Secondary, Foreground = EditorTheme.TextSub,
        Margin = new Thickness(8), TextWrapping = TextWrapping.Wrap };
}
