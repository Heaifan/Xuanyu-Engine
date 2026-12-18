using XuanYu.Runtime;

namespace XuanYu.Editor.Xyr;

public sealed partial class XyrWorkflowDraft
{
    public bool CanUseRegistry(XyrWorkflowRegistry registry) =>
        SupportsSteps(Steps, registry) && _undo.All(steps => SupportsSteps(steps, registry)) &&
        _redo.All(steps => SupportsSteps(steps, registry));

    public static bool SupportsSteps(IReadOnlyList<XyrWorkflowStep> steps, XyrWorkflowRegistry registry)
    {
        var definitions = registry.Instructions.ToDictionary(i => i.Id, StringComparer.Ordinal);
        return Matches(steps, definitions);
    }

    private static bool Matches(IReadOnlyList<XyrWorkflowStep> steps,
        IReadOnlyDictionary<string, XyrWorkflowInstruction> definitions)
    {
        foreach (var step in steps)
        {
            if (!definitions.TryGetValue(step.InstructionId, out var instruction) ||
                step.Arguments.Count != instruction.Parameters.Count ||
                instruction.Parameters.Any(p => !step.Arguments.ContainsKey(p.Id))) return false;
            if (!Matches(step.Then ?? [], definitions) || !Matches(step.Else ?? [], definitions)) return false;
        }
        return true;
    }
}