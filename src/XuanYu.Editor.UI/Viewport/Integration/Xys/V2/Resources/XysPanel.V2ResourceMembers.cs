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
            InspectNestedMember(_document.Package.Templates[owner], member);
        }
        return new(path, member.Name, "Types/model", Select, ResourceMembers(root, member.TemplateId, path, false),
            Asset: _document.Package.Templates[member.TemplateId].Representation?.Asset);
    }
}