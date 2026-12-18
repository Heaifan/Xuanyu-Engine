using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.Xyl;

public sealed partial class XylCompositeEditSession
{
    private readonly Stack<XylCompositeDefinition> _undo = new(), _redo = new();
    private string _baseline = XylCompositeJson.Serialize(Blank());
    public XylCompositeDefinition Definition { get; private set; } = Blank();
    public Guid? AssetId { get; private set; }
    public string Source => XylCompositeJson.Serialize(Definition);
    public bool IsDirty => Source != _baseline;
    public static XylCompositeDefinition Blank() => new("新建复合模型", [], [], []);

    public void New() => Reset(Blank(), null);
    public void Open(ProjectResources resources, string path)
    {
        var (id, model) = resources.OpenXylModel(path);
        if (model is not XylCompiledCompositeModel composite)
            throw new InvalidOperationException("请选择复合模型资产。");
        Reset(composite.Definition, id);
    }
    private void Reset(XylCompositeDefinition definition, Guid? id)
    {
        Definition = definition; AssetId = id; _baseline = Source;
        _undo.Clear(); _redo.Clear();
    }
    public bool ApplySource(ProjectResources resources, string source) =>
        Commit(resources, XylCompositeJson.DeserializeDefinition(source));
    public bool Apply(ProjectResources resources, XylCompositeDefinition definition) =>
        Commit(resources, XylCompositeJson.DeserializeDefinition(XylCompositeJson.Serialize(definition)));
    private bool Commit(ProjectResources resources, XylCompositeDefinition snapshot)
    {
        if (Source == XylCompositeJson.Serialize(snapshot)) return false;
        // 未完成的装配可以编辑，但不能执行或保存。
        resources.ValidateXylCompositeDraft(snapshot, AssetId);
        _undo.Push(Definition); _redo.Clear(); Definition = snapshot; return true;
    }
    public bool Undo() => Move(_undo, _redo);
    public bool Redo() => Move(_redo, _undo);
    private bool Move(Stack<XylCompositeDefinition> from, Stack<XylCompositeDefinition> to)
    {
        if (!from.TryPop(out var definition)) return false;
        to.Push(Definition); Definition = definition; return true;
    }
    public XylCompositeTraceResult Evaluate(ProjectResources resources) =>
        resources.CompileXylComposite(Definition, AssetId).EvaluateTraced();
    public string Save(ProjectResources resources, string? name = null)
    {
        if (AssetId is Guid id && name is null)
        {
            string path = resources.UpdateXylCompositeModel(id, Definition);
            _baseline = Source; return path;
        }
        string created = resources.CreateXylCompositeModel(name ?? Definition.Name, Definition);
        AssetId = resources.ReadIdentity(created)!.Value; _baseline = Source; return created;
    }
}