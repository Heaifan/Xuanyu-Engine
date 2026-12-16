using XuanYu.Runtime;

namespace XuanYu.Editor.Xyr;

public sealed partial class XyrWorkflowDraft
{
    public XyrWorkflowStep InsertWithMatchingInputs(XyrWorkflowSlot slot,
        XyrWorkflowInstruction instruction, XyrWorkflowRegistry registry)
    {
        var step = CreateStep(instruction);
        var args = new Dictionary<string, string>(step.Arguments, StringComparer.Ordinal);
        var next = InsertInto(Steps, slot, step);
        var available = FindAvailableVariables(next, step.Id, registry);
        foreach (var parameter in instruction.Parameters)
            if (parameter.MatchingInputName is { } name && available.Contains(name))
                args[parameter.Id] = name;
        step = step with { Arguments = Freeze(args) };
        Commit(Replace(next, step.Id, _ => step));
        return step;
    }
}