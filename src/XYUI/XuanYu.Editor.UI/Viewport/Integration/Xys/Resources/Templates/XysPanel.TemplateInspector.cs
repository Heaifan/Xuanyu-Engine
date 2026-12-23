using Avalonia.Controls;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void RefreshTemplateInspector(JsonObject root, JsonObject template)
    {
        var definition = _document.Package.Templates[_resource];
        if (_mode == 4) { InspectPreviewNode(root, new PreviewNode(definition, null, null, "", definition.Name), null); return; }
        if (_field.Length == 0) { InspectEntityRoot(definition); return; }
        if (_mode == 2) { InspectEntityDefinition(root, template, definition); return; }
        InspectAssemblyMember(root, template, definition, definition.Members.Single(m => m.Id == _field));
    }
    private void AddMemberComponent(XysMember member) => Run(() =>
    {
        RequireValidSource(); ChooseComponent(member.Components.Select(c => c.Component.Schema.Id).ToHashSet(), id => ApplyMemberComponent(member, id, true));
    });
    private void ChangeMemberComponent(XysMember member, string id, bool add) => Run(() =>
    {
        RequireValidSource(); ShowForm("\u79FB\u9664\u6210\u5458\u7EC4\u4EF6", Hint("\u4EC5\u5F71\u54CD\u8BE5\u6210\u5458\uFF0C\u4E0D\u6539\u53D8\u6765\u6E90\u6A21\u677F\u3002"), () => ApplyMemberComponent(member, id, add));
    });
    private void ApplyMemberComponent(XysMember member, string id, bool add)
    {
        bool inherited = _document.Package.Templates[member.TemplateId].Components.Any(c => c.Component.Schema.Id == id);
        _document.Edit(root => XysTemplateEdits.ChangeMemberComponent(Member(root), id, inherited, add)); Refresh(true); AutoSave();
    }
}