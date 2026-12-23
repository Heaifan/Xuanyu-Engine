using System.Text.Json.Nodes;
using XuanYu.World.Xys;

namespace XuanYu.Editor.Xys;

public sealed class XysEditDocument
{
    public const string Blank = """
        {"format":"XYS","version":"0.2.0","types":[],"properties":[],"components":[],"templates":[]}
        """;
    private readonly Stack<XysPackage> _undo = new(), _redo = new();
    private XysPackage _package = XysPackage.Parse(Blank);
    private readonly XysAssetWorkspace? _asset;
    public XysEditDocument() { }
    public XysEditDocument(XysAssetWorkspace asset) => _asset = asset;
    public XysPackage Package => _asset?.Package ?? _package;
    public string Source => _asset?.Document.Source ?? Package.ToJson();
    public bool CanUndo => _asset?.Document.CanUndo ?? _undo.Count > 0;
    public bool CanRedo => _asset?.Document.CanRedo ?? _redo.Count > 0;
    public bool ApplySource(string source) => _asset is not null ? _asset.ApplySource(source) : Commit(XysPackage.Parse(source));
    public bool Edit(Action<JsonObject> edit)
    {
        var candidate = JsonNode.Parse(Package.ToJson())!.AsObject();
        edit(candidate);
        return Commit(XysPackage.Parse(candidate.ToJsonString()));
    }
    public XysImportPreview PrepareImport(string source, XysImportMode mode) =>
        XysImportPreview.Build(Package, source, mode);
    public bool ApplyImport(XysImportPreview preview)
    {
        if (!ReferenceEquals(Package, preview.Original))
            throw new InvalidOperationException("资源已变化，请重新预览导入。");
        return Commit(preview.Candidate);
    }
    private bool Commit(XysPackage candidate)
    {
        if (_asset is not null) return _asset.ApplyProjection(candidate);
        if (JsonNode.DeepEquals(JsonNode.Parse(Source), JsonNode.Parse(candidate.ToJson()))) return false;
        _undo.Push(Package); _redo.Clear(); _package = candidate; return true;
    }
    public bool Undo() => _asset?.History(false) ?? Move(_undo, _redo);
    public bool Redo() => _asset?.History(true) ?? Move(_redo, _undo);
    private bool Move(Stack<XysPackage> from, Stack<XysPackage> to)
    {
        if (!from.TryPop(out var package)) return false;
        to.Push(Package); _package = package; return true;
    }
    public void Open(string source)
    {
        if (_asset is not null) throw new InvalidOperationException("请先退出独立资产。");
        _package = XysPackage.Parse(source); _undo.Clear(); _redo.Clear();
    }
    public void Save(string path)
    {
        if (_asset is not null) throw new InvalidOperationException("独立资产不能作为资源包保存。");
        Package.Save(path);
    }
}