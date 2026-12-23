using System.Text.Json;
using System.Text.Json.Nodes;
using XuanYu.World.Xys;

namespace XuanYu.Editor.Xys;

public sealed class XysAssetEditDocument
{
    private readonly Stack<XysAssetDocument> _undo = new(), _redo = new();
    private XysAssetDocument _saved;

    public XysAssetEditDocument(XysAssetDocument asset)
    {
        Asset = _saved = asset;
    }

    public XysAssetDocument Asset { get; private set; }
    public string Source => Asset.ToJson();
    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;
    public bool IsDirty => !Same(Asset, _saved);

    public bool ApplySource(string source)
    {
        var candidate = XysAssetDocument.Parse(source);
        if (candidate.Kind != Asset.Kind || candidate.Id != Asset.Id)
            throw new InvalidOperationException("不能修改独立资产的类别或定义 ID。");
        if (Same(Asset, candidate)) return false;
        _undo.Push(Asset); _redo.Clear(); Asset = candidate;
        return true;
    }

    public bool Edit(Action<JsonObject> edit)
    {
        var root = JsonNode.Parse(Source)!.AsObject();
        edit(root["definition"]!.AsObject());
        return ApplySource(root.ToJsonString());
    }

    public bool Undo() => Move(_undo, _redo);
    public bool Redo() => Move(_redo, _undo);
    public void MarkSaved() => _saved = Asset;

    private bool Move(Stack<XysAssetDocument> from, Stack<XysAssetDocument> to)
    {
        if (!from.TryPop(out var asset)) return false;
        to.Push(Asset); Asset = asset;
        return true;
    }

    private static bool Same(XysAssetDocument left, XysAssetDocument right) =>
        left.Kind == right.Kind && JsonElement.DeepEquals(left.Definition, right.Definition);
}