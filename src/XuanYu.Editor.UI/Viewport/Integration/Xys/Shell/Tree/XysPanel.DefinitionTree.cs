using Avalonia.Controls;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private EntityTreeNode BuildDefinitionTree(XysTemplate definition)
    {
        var root = Root;
        var children = definition.Members.Select(m => BuildMemberTree(root, definition, m, m.Id, true)).ToArray();
        return new("", definition.Name, "Types/model", () => SelectDefinitionNode(""), children,
            Asset: definition.Representation?.Asset, Value: "\u2014", Origin: definition.Id);
    }
    private EntityTreeNode BuildMemberTree(JsonObject root, XysTemplate owner, XysMember member, string path, bool direct)
    {
        var source = _document.Package.Templates[member.TemplateId];
        var children = source.Members.Select(m => BuildMemberTree(root, source, m, path + "/" + m.Id, false)).ToArray();
        void OpenOwner()
        {
            SelectResource("templates", owner.Id, 3);
            _field = member.Id; Refresh(false); NavigateSource();
        }
        void OpenSource() => SelectResource("templates", source.Id, source.Members.Count == 0 ? 2 : 3);
        void Select()
        {
            if (direct && _mode != 4) SelectDefinitionNode(member.Id);
            else if (_mode == 3)
            {
                _field = _v2Field = ""; RefreshResources();
                InspectNestedMember(owner, member);
            }
            else
            {
                _field = ""; _inspector.Children.Clear();
                _inspector.Children.Add(EntityInspectorHead(member.Name, "\u53EA\u8BFB\u6210\u5458\u5F15\u7528 \u00B7 " + member.Id, source));
                var panel = InspectorSection("\u6210\u5458 \u00B7 " + member.Name);
                panel.Children.Add(Property("\u6765\u6E90\u6A21\u677F", Hint(source.Name)));
                panel.Children.Add(Property("\u7A33\u5B9A ID", Hint(member.Id)));
                panel.Children.Add(Property("\u6BCF\u4EFD\u5C55\u5F00", Hint(source.EntityCount.ToString())));
                panel.Children.Add(Hint("\u53EA\u8BFB\u5F15\u7528\u8282\u70B9\u3002\u7F16\u8F91\u6240\u5C5E\u6A21\u677F\u4F1A\u5F71\u54CD\u8BE5\u6A21\u677F\u7684\u5F15\u7528\u3002"));
                panel.Children.Add(Command("\u6253\u5F00\u6240\u5C5E\u6A21\u677F\u7F16\u8F91", OpenOwner));
                panel.Children.Add(Command("\u6253\u5F00\u6765\u6E90\u6A21\u677F", OpenSource));
            }
        }
        ContextMenu Context() => new() { ItemsSource = direct && _mode != 4 ? new[] {
            Menu("\u7F16\u8F91\u6210\u5458", () => { _field = member.Id; EditMember(false); }),
            Menu("\u6253\u5F00\u6765\u6E90\u6A21\u677F", OpenSource), Menu("\u590D\u5236\u6210\u5458", () => { _field = member.Id; CopyTemplateMember(); }),
            Menu("\u5220\u9664\u6210\u5458", () => { _field = member.Id; RemoveTemplateMember(); }) }
            : new[] { Menu("\u6253\u5F00\u6240\u5C5E\u6A21\u677F\u7F16\u8F91", OpenOwner), Menu("\u6253\u5F00\u6765\u6E90\u6A21\u677F", OpenSource) } };
        string summary = _mode == 3 ? MemberOverrideText(root, owner.Id, member.Id) : "";
        return new(path, member.Name, "Types/model", Select, children, Context, source.Representation?.Asset,
            summary, source.Name);
    }
}