using Avalonia.Controls;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private bool CanCreateXyl(ProjectFileNode? target) => CanManageFiles &&
        target is { IsDirectory: true } &&
        Path.GetRelativePath(RequireResources().Project.RootPath, target.Path) != "." &&
        RequireResources().ResolveFolderBinding(target.Path) == FolderSystem.Xyl;

    private MenuItem XylCreationMenu(Func<ProjectFileNode?> target)
    {
        MenuItem Item(string title, ProjectResourceKind kind) =>
            ProjectMenuItem(title, () => RunAsync(() => CreateXylAsync(target(), kind, title)));
        return ResourceMenuGroup("XYL 专业资产",
            Item("新建数学对象", ProjectResourceKind.XylObject),
            Item("新建数学模型", ProjectResourceKind.XylModel),
            Item("新建实验工程", ProjectResourceKind.XylExperiment));
    }

    private Task CreateXylAsync(ProjectFileNode? target, ProjectResourceKind kind, string title)
    {
        if (!CanCreateXyl(target)) throw new InvalidOperationException("请选择绑定 XYL 的目录并停止模拟。");
        var resources = RequireResources();
        string parent = target!.Path;
        var name = new TextBox { Text = title };
        ShowPrompt(title, "输入资产名称", name, "创建", () =>
            ApplyFileOperation(resources, () => resources.CreateXylStarterAsset(parent, name.Text ?? "", kind)));
        return Task.CompletedTask;
    }
}