using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public sealed class XylEditDocument
{
    private readonly Stack<XylCompiledModel> _undo = new(), _redo = new();
    public XylCompiledModel Model { get; private set; } = XylCompiledModel.Compile(Blank());
    public string Source => XylModelJson.Serialize(Model);
    public bool ApplySource(string source) => Commit(XylModelJson.Deserialize(source));
    public bool ApplyDefinition(XylModelDefinition definition) => Commit(XylCompiledModel.Compile(definition));
    public bool ApplyTable(string name, string description, IEnumerable<XylModelTableRow> parameters,
        IEnumerable<XylModelTableRow> outputs) => ApplyDefinition(new(name,
            parameters.Select(row => row.ToParameter()).ToArray(),
            outputs.Select(row => row.ToOutput()).ToArray(), description));
    public bool Undo() => Move(_undo, _redo);
    public bool Redo() => Move(_redo, _undo);
    public void Reset(XylModelDefinition definition)
    {
        Model = XylCompiledModel.Compile(definition);
        _undo.Clear(); _redo.Clear();
    }
    public static XylModelDefinition Blank() => new("新建数学模型", [], [new("y", "0")]);
    public static XylModelDefinition Decay() => new("指数衰减模型",
        [new("a", XylValue.FromNumber(100)), new("k", XylValue.FromNumber(0.3)),
         new("t", XylValue.FromNumber(5))], [new("y", "a * exp(-k * t)")]);

    private bool Commit(XylCompiledModel candidate)
    {
        if (Source == XylModelJson.Serialize(candidate)) return false;
        _undo.Push(Model); _redo.Clear(); Model = candidate; return true;
    }
    private bool Move(Stack<XylCompiledModel> from, Stack<XylCompiledModel> to)
    {
        if (!from.TryPop(out var model)) return false;
        to.Push(Model); Model = model; return true;
    }
}