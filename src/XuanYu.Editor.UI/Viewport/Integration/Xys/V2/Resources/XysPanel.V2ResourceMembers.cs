using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private IReadOnlyList<EntityTreeNode> BuildResourceMembers(string root, string path) =>
        ResourceMembers(root, root, path, true);
    private IReadOnlyList<EntityTreeNode> ResourceMembers(string root, string owner, string path, bool direct) =>
        _document.Package.Templates[owner].Members.Select(member => ResourceMember(root, owner, member, path + "/" + member.Id, direct)).ToArray();
    private EntityTreeNode ResourceMember(string root, string owner, XysMember member, string path, bool direct)
    {
        void Select()
        {
            SelectResource("templates", root, 3);
            if (direct) { _field = member.Id; Refresh(false); NavigateSource(); return; }
            _inspector.Children.Clear();
            var panel = InspectorSection("只读来源节点 · " + member.Name);
            panel.Children.Add(Property("来源模板", Hint(_document.Package.Templates[member.TemplateId].Name)));
            panel.Children.Add(Property("稳定 ID", Hint(member.Id)));
            panel.Children.Add(Command("打开所属模板编辑", () =>
            { SelectResource("templates", owner, 3); _field = member.Id; Refresh(false); NavigateSource(); }));
        }
        return new(path, member.Name, "Types/data", Select, ResourceMembers(root, member.TemplateId, path, false));
    }
}