using System.Text.Json.Nodes;
using XuanYu.World.Xys;

namespace XuanYu.Editor.Xys;

public sealed class XysEditDocument
{
    public const string Blank = """
        {"format":"XYS","version":"0.1.0","types":[],"components":[],"relationTypes":[],"templates":[]}
        """;
    private readonly Stack<XysPackage> _undo = new(), _redo = new();
    public XysPackage Package { get; private set; } = XysPackage.Parse(Blank);
    public string Source => Package.ToJson();
    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    public bool ApplySource(string source) => Commit(XysPackage.Parse(source));
    public bool Edit(Action<JsonObject> edit)
    {
        var candidate = JsonNode.Parse(Source)!.AsObject();
        edit(candidate);
        return ApplySource(candidate.ToJsonString());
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
        if (JsonNode.DeepEquals(JsonNode.Parse(Source), JsonNode.Parse(candidate.ToJson()))) return false;
        _undo.Push(Package); _redo.Clear(); Package = candidate; return true;
    }

    public bool Undo() => Move(_undo, _redo);
    public bool Redo() => Move(_redo, _undo);
    private bool Move(Stack<XysPackage> from, Stack<XysPackage> to)
    {
        if (!from.TryPop(out var package)) return false;
        to.Push(Package); Package = package; return true;
    }

    public void Open(string source)
    {
        Package = XysPackage.Parse(source); _undo.Clear(); _redo.Clear();
    }
    public void Save(string path) => Package.Save(path);
}