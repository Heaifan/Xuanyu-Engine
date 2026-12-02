using Avalonia.Controls;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private EntityTreeNode BuildDefinitionTree(XysTemplate definition)
    {
        var children = definition.Members.Select(m => BuildMemberTree(definition, m, m.Id, true)).ToArray();
        return new("", definition.Name, "Types/data", () => SelectDefinitionNode(""), children);
    }
    private EntityTreeNode BuildMemberTree(XysTemplate owner, XysMember member, string path, bool direct)
    {
        var source = _document.Package.Templates[member.TemplateId];
        var children = source.Members.Select(m => BuildMemberTree(source, m, path + "/" + m.Id, false)).ToArray();
        void OpenOwner()
        {
            SelectResource("templates", owner.Id, 3);
            _field = member.Id; Refresh(false); NavigateSource();
        }
        void OpenSource() => SelectResource("templates", source.Id, source.Members.Count == 0 ? 2 : 3);
        void Select()
        {
            if (direct && _mode != 4) SelectDefinitionNode(member.Id);
            else
            {
                _field = "";
                _inspector.Children.Clear();
                var panel = InspectorSection("成员 · " + member.Name);
                panel.Children.Add(Property("来源模板", Hint(source.Name)));
                panel.Children.Add(Property("数量", Hint(member.Count.ToString())));
                panel.Children.Add(Property("每份展开", Hint(source.EntityCount.ToString())));
                panel.Children.Add(Hint("此节点由来源组合定义。"));
                panel.Children.Add(Command("打开所属模板编辑", OpenOwner));
                panel.Children.Add(Command("打开来源模板", OpenSource));
            }
        }
        ContextMenu Context() => new() { ItemsSource = direct && _mode != 4 ? new[] {
            Menu("编辑成员", () => { _field = member.Id; EditMember(false); }),
            Menu("打开来源模板", OpenSource), Menu("复制成员", () => { _field = member.Id; CopyTemplateMember(); }),
            Menu("删除成员", () => { _field = member.Id; RemoveTemplateMember(); }) }
            : new[] { Menu("打开所属模板编辑", OpenOwner), Menu("打开来源模板", OpenSource) } };
        return new(path, member.Name + "  ×" + member.Count, "Types/data", Select, children, Context);
    }
}