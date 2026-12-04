using XuanYu.Editor.UI.Right;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class ProjectWorkspaceInspector
{
    private void AddIdentity(ProjectFileNode node)
    {
        var group = new RightPropertyGroup("资源身份");
        try
        {
            var id = _wb.Project.Resources!.ReadIdentity(node.Path);
            group.AddText("GUID", id?.ToString("D") ?? "未登记（请刷新资源）");
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
        { group.AddText("状态", error.Message); }
        _body.Children.Add(group);
    }
}