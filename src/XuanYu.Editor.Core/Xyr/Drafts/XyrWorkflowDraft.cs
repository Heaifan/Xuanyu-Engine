using System.Collections.ObjectModel;
using XuanYu.Runtime;

namespace XuanYu.Editor.Xyr;

public sealed partial class XyrWorkflowDraft
{
    private readonly Stack<IReadOnlyList<XyrWorkflowStep>> _undo = new(), _redo = new();
    public IReadOnlyList<XyrWorkflowStep> Steps { get; private set; } = Array.Empty<XyrWorkflowStep>();
    public XyrWorkflowRegistry? Registry { get; set; }
    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    public void Load(IReadOnlyList<XyrWorkflowStep> steps)
    { Steps = steps; _undo.Clear(); _redo.Clear(); }

    public void ApplySource(string source)
    {
        var steps = XyrWorkflowJson.Deserialize(source, Registry ?? DefaultNamesRegistry);
        if (XyrWorkflowJson.SerializeDraft(Steps) != XyrWorkflowJson.SerializeDraft(steps)) Commit(steps);
    }

    public XyrWorkflowStep Insert(XyrWorkflowSlot slot, XyrWorkflowInstruction instruction)
    {
        var step = CreateStep(instruction);
        Commit(InsertInto(Steps, slot, step));
        return step;
    }

    private static XyrWorkflowStep CreateStep(XyrWorkflowInstruction instruction) =>
        new(instruction.Id, Freeze(instruction.Parameters.ToDictionary(p => p.Id, p => p.DefaultValue,
            StringComparer.Ordinal)), instruction.HasBranches ? [] : null, instruction.HasBranches ? [] : null);

    public XyrWorkflowStep Paste(XyrWorkflowStep source, XyrWorkflowSlot slot)
    {
        var step = Clone(source);
        Commit(InsertInto(Steps, slot, step));
        return step;
    }

    public void Delete(Guid id)
    {
        var location = Find(id);
        Commit(RemoveFrom(Steps, location.Slot));
    }

    public void SetArguments(Guid id, IReadOnlyDictionary<string, string> arguments) =>
        SetDetails(id, arguments, Find(id).Step.Comment);

    public void SetComment(Guid id, string? comment) => SetDetails(id, Find(id).Step.Arguments, comment);

    public void SetDetails(Guid id, IReadOnlyDictionary<string, string> arguments, string? comment)
    {
        var step = Find(id).Step;
        comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        if (step.Comment == comment && step.Arguments.Count == arguments.Count && step.Arguments.All(p =>
            arguments.TryGetValue(p.Key, out var value) && value == p.Value)) return;
        Commit(Replace(Steps, id, s => s with { Arguments = Freeze(arguments), Comment = comment }));
    }

    public void Move(Guid id, XyrWorkflowSlot target)
    {
        var source = Find(id);
        _ = GetBlock(Steps, target);
        if (target.Owner is Guid owner && Contains(source.Step, owner))
            throw new InvalidOperationException("不能把指令移动到自身或其子分支。");
        if (source.Slot.Owner == target.Owner && source.Slot.Otherwise == target.Otherwise)
        {
            if (target.Index == source.Slot.Index || target.Index == source.Slot.Index + 1) return;
            if (source.Slot.Index < target.Index) target = target with { Index = target.Index - 1 };
        }
        Commit(InsertInto(RemoveFrom(Steps, source.Slot), target, source.Step));
    }

    public (XyrWorkflowStep Step, XyrWorkflowSlot Slot) Find(Guid id) =>
        Locate(Steps, XyrWorkflowSlot.Root(0), id) ?? throw new ArgumentException($"未找到工作流指令：{id}");

    public bool Has(Guid id) => Locate(Steps, XyrWorkflowSlot.Root(0), id) is not null;
    public void Clear() { if (Steps.Count > 0) Commit(Array.Empty<XyrWorkflowStep>()); }
    public void Undo() { if (CanUndo) { _redo.Push(Steps); Steps = _undo.Pop(); } }
    public void Redo() { if (CanRedo) { _undo.Push(Steps); Steps = _redo.Pop(); } }

    private void Commit(IReadOnlyList<XyrWorkflowStep> next)
    { _undo.Push(Steps); _redo.Clear(); Steps = next; }

    private static IReadOnlyDictionary<string, string> Freeze(IReadOnlyDictionary<string, string> args) =>
        new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(args, StringComparer.Ordinal));
}