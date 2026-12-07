using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.Xyl;

public sealed class XylMathEditSession
{
    private sealed record HistoryEntry(XylMathModelDefinition Definition, IReadOnlyDictionary<string, string> Renames);
    private readonly Stack<HistoryEntry> _undo = new(), _redo = new();
    public IReadOnlyDictionary<string, string> LastRenames { get; private set; } = new Dictionary<string, string>();
    private string _baseline = XylMathModelJson.Serialize(Blank());
    public XylMathModelDefinition Definition { get; private set; } = Blank();
    public Guid? AssetId { get; private set; }
    public string Source => XylMathModelJson.Serialize(Definition);
    public bool IsDirty => Source != _baseline;
    public static XylMathModelDefinition Blank() => new("新建数学模型", [], [], [],
        new Dictionary<string, Guid>());

    public void New() => Reset(Blank(), null);
    public void Open(Guid id, XylCompiledMathModel model) => Reset(model.Definition, id);
    private void Reset(XylMathModelDefinition definition, Guid? id)
    {
        Definition = definition; AssetId = id; _baseline = Source;
        _undo.Clear(); _redo.Clear(); LastRenames = new Dictionary<string, string>();
    }
    public bool ApplySource(string source) => Commit(XylMathModelJson.Deserialize(source));
    public bool ApplyDefinition(XylMathModelDefinition definition) => ApplySource(XylMathModelJson.Serialize(definition));
    public bool ApplyTable(string name, string description, IEnumerable<XylModelTableRow> inputs,
        IEnumerable<XylModelTableRow> formulas, IReadOnlyList<string> outputs,
        IReadOnlyDictionary<string, string>? renames = null) => ApplyRenamedDefinition(Definition with
        {
            Name = name, Description = description, Inputs = inputs.Select(r => r.ToParameter()).ToArray(),
            Formulas = formulas.Select(r => r.ToOutput()).ToArray(), Outputs = outputs
        }, renames);
    public bool RenameVariable(string previous, string next)
    {
        if (previous == next) return false;
        if (!Definition.Inputs.Any(p => p.Name == previous) && !Definition.Formulas.Any(f => f.Name == previous))
            throw new XylModelException("未定义变量：" + previous);
        var renames = new Dictionary<string, string>(StringComparer.Ordinal) { [previous] = next };
        return ApplyRenamedDefinition(Definition with
        {
            Inputs = Definition.Inputs.Select(p => p.Name == previous ? p with { Name = next } : p).ToArray(),
            Formulas = Definition.Formulas.Select(f => f.Name == previous ? f with { Name = next } : f).ToArray(),
            Outputs = Definition.Outputs.Select(n => n == previous ? next : n).ToArray()
        }, renames);
    }
    private bool ApplyRenamedDefinition(XylMathModelDefinition definition, IReadOnlyDictionary<string, string>? renames)
    {
        if (renames is null || renames.Count == 0) return ApplyDefinition(definition);
        var formulas = definition.Formulas.Select(f => f with
        { Expression = XylExpressionWiring.ReplaceVariables(f.Expression, renames) }).ToArray();
        return Commit(XylMathModelJson.Deserialize(XylMathModelJson.Serialize(definition with { Formulas = formulas })), renames);
    }
    private bool Commit(XylMathModelDefinition definition, IReadOnlyDictionary<string, string>? renames = null)
    {
        LastRenames = renames ?? new Dictionary<string, string>();
        if (Source == XylMathModelJson.Serialize(definition)) return false;
        _undo.Push(new(Definition, Reverse(LastRenames))); _redo.Clear(); Definition = definition; return true;
    }
    public bool Undo() => Move(_undo, _redo);
    public bool Redo() => Move(_redo, _undo);
    private bool Move(Stack<HistoryEntry> from, Stack<HistoryEntry> to)
    {
        if (!from.TryPop(out var entry)) return false;
        LastRenames = entry.Renames; to.Push(new(Definition, Reverse(LastRenames))); Definition = entry.Definition; return true;
    }
    private static IReadOnlyDictionary<string, string> Reverse(IReadOnlyDictionary<string, string> renames) =>
        renames.ToDictionary(p => p.Value, p => p.Key, StringComparer.Ordinal);
    public XylModelTraceResult Evaluate(ProjectResources resources) =>
        resources.CompileXylMathModel(Definition, AssetId).EvaluateTraced();
    public IReadOnlyDictionary<string, XylValue?> FormulaVariables(ProjectResources resources, string editingName)
    {
        var values = Definition.Inputs.ToDictionary(p => p.Name, p => (XylValue?)p.DefaultValue, StringComparer.Ordinal);
        foreach (var formula in Definition.Formulas)
            if (formula.Name != editingName) values.Add(formula.Name, null);
        try
        {
            // 公式编辑的试算不依赖公开输出的选择，也不修改当前声明。
            var candidate = Definition with { Outputs = [editingName] };
            var trace = resources.CompileXylMathModel(candidate, AssetId).EvaluateTraced();
            foreach (var item in trace.Outputs)
                if (values.ContainsKey(item.OutputName) && item.Trace.Value is XylValue value &&
                    trace.Error?.OutputName != item.OutputName) values[item.OutputName] = value;
        }
        catch (XylModelException) { /* 未完成的公式仍可引用已声明的变量。 */ }
        return values;
    }
    public string Save(ProjectResources resources, string? name = null)
    {
        if (AssetId is Guid id && name is null)
        {
            string path = resources.UpdateXylMathModel(id, Definition);
            _baseline = Source; return path;
        }
        string created = resources.CreateXylMathModel(name ?? Definition.Name, Definition);
        AssetId = resources.ReadIdentity(created)!.Value; _baseline = Source; return created;
    }
}