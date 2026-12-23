using System.Text.Json.Nodes;
using XuanYu.World.Xys;

namespace XuanYu.Editor.Xys;

public sealed class XysAssetWorkspace
{
    private readonly Dictionary<Guid, XysAssetDocument> _assets;
    private readonly Guid _id;

    public XysAssetWorkspace(Guid id, XysAssetEditDocument document,
        IReadOnlyDictionary<Guid, XysAssetDocument> assets)
    {
        _id = id; Document = document; _assets = assets.ToDictionary(p => p.Key, p => p.Value);
        Package = Project(document.Asset);
    }

    public XysAssetEditDocument Document { get; }
    public XysPackage Package { get; private set; }

    private XysPackage Project(XysAssetDocument asset)
    {
        var candidate = new Dictionary<Guid, XysAssetDocument>(_assets) { [_id] = asset };
        return XysAssetAssembler.AssembleForEditing(candidate);
    }

    public bool ApplySource(string source)
    {
        var candidate = XysAssetDocument.Parse(source);
        if (candidate.Kind != Document.Asset.Kind || candidate.Id != Document.Asset.Id)
            throw new InvalidOperationException("不能修改独立资产的类别或定义 ID。");
        XysPackage projected = Project(candidate);
        if (!Document.ApplySource(source)) return false;
        Package = projected; return true;
    }

    public bool ApplyProjection(XysPackage candidate)
    {
        var active = Document.Asset;
        var section = XysAssetAssembler.EditingSection(active.Kind);
        var before = JsonNode.Parse(Package.ToJson())!.AsObject();
        var after = JsonNode.Parse(candidate.ToJson())!.AsObject();
        RemoveActive(before, section, active.Id); RemoveActive(after, section, active.Id);
        if (!JsonNode.DeepEquals(before, after))
            throw new InvalidOperationException("只允许修改当前独立资产；请从目录树打开其他资产。");
        var definition = XysAssetAssembler.ExportDefinition(candidate, active, _assets);
        var raw = JsonNode.Parse(Document.Source)!.AsObject();
        raw["definition"] = definition;
        return ApplySource(raw.ToJsonString());
    }

    private static void RemoveActive(JsonObject root, string section, string id)
    {
        var list = root[section]!.AsArray();
        var selected = list.SingleOrDefault(n => n!["id"]!.GetValue<string>() == id)
            ?? throw new InvalidOperationException("不能从文档中删除或改写当前独立资产 ID。");
        list.Remove(selected);
    }

    public bool History(bool redo)
    {
        if (!(redo ? Document.Redo() : Document.Undo())) return false;
        Package = Project(Document.Asset); return true;
    }
}