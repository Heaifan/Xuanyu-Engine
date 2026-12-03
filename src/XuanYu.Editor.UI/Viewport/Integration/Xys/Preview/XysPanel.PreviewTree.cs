using Avalonia.Controls;
using XuanYu.Editor.Xys;
using XuanYu.World.Ecs;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private sealed record PreviewNode(XysTemplate Template, XysTemplate? Owner, XysMember? Member,
        string Path, string Label, XysInstance? Instance = null);
    private EntityTreeNode BuildExpectedPreview(XysTemplate definition)
    {
        var package = _document.Package; var root = Root;
        EntityTreeNode Build(PreviewNode node)
        {
            var children = node.Template.Members.Select(m => Build(new PreviewNode(package.Templates[m.TemplateId],
                node.Template, m, PreviewPath(node.Path, m.Id), m.Name))).ToArray();
            return PreviewTreeRow(root, node, children, null);
        }
        return Build(new PreviewNode(definition, null, null, "", definition.Name));
    }
    private EntityTreeNode BuildGeneratedPreview(XysInstantiation result, EcsWorld world)
    {
        var package = _document.Package; var root = Root;
        var groups = result.Instances.Where(i => i.Parent.HasValue).ToLookup(i => i.Parent!.Value);
        EntityTreeNode Build(XysInstance item, XysTemplate? owner, string parentPath)
        {
            var template = package.Templates[item.TemplateId];
            var member = owner?.Members.Single(m => m.Id == item.SlotId);
            string path = member is null ? "" : PreviewPath(parentPath, member.Id);
            var node = new PreviewNode(template, owner, member, path, member?.Name ?? template.Name, item);
            return PreviewTreeRow(root, node, groups[item.Entity].Select(i => Build(i, template, path)).ToArray(), world);
        }
        return Build(result.Instances[0], null, "");
    }
    private static string PreviewPath(string parent, string id) => parent.Length == 0 ? id : parent + "/" + id;
    private EntityTreeNode PreviewTreeRow(System.Text.Json.Nodes.JsonObject root, PreviewNode node,
        IReadOnlyList<EntityTreeNode> children, EcsWorld? world) => new(node.Path, node.Label, "Types/model", () =>
        {
            InspectPreviewNode(root, node, world);
            NavigatePreviewSource(node.Owner?.Id ?? node.Template.Id, node.Member?.Id ?? "");
        }, children, Asset: node.Template.Representation?.Asset, Value: node.Template.Name,
        Origin: children.Count == 0 ? "\u57FA\u7840" : "\u590D\u5408");
    private void NavigatePreviewSource(string owner, string member)
    {
        if (_draft || XysSourceIndex.Find(_source.Text ?? "", "templates", owner, member, "members") is not { } range) return;
        _source.CaretIndex = range.Start; _source.SelectionStart = range.Start;
        _source.SelectionEnd = range.Start + range.Length; UpdateSourcePosition();
    }
    private void OpenPreviewOwner(PreviewNode node)
    {
        if (node.Owner is not { } owner || node.Member is not { } member) return;
        SelectResource("templates", owner.Id, 3);
        _field = member.Id; Refresh(false); NavigateSource();
    }
}