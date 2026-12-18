using XuanYu.Runtime;

namespace XuanYu.Editor.Xyr;

public sealed partial class XyrWorkflowDraft
{
    private static readonly XyrWorkflowRegistry DefaultNamesRegistry = XyrWorkflowRegistry.CreateDefault();

    public IReadOnlyList<string> AssignedNames(string instructionId) =>
        AssignedNames(instructionId, Registry ?? DefaultNamesRegistry);

    public IReadOnlyList<string> AssignedNames(string instructionId, XyrWorkflowRegistry registry)
    {
        var definitions = registry.Instructions.ToDictionary(i => i.Id, StringComparer.Ordinal);
        var names = new HashSet<string>(StringComparer.Ordinal);
        bool variables = definitions.TryGetValue(instructionId, out var selected) && selected.WritesVariable;
        CollectNames(Steps, instructionId, variables, definitions, names);
        return names.OrderBy(n => n, StringComparer.Ordinal).ToArray();
    }

    public IReadOnlyList<string> AvailableVariables(Guid before) =>
        AvailableVariables(before, Registry ?? DefaultNamesRegistry);

    public IReadOnlyList<string> AvailableVariables(Guid before, XyrWorkflowRegistry registry) =>
        FindAvailableVariables(Steps, before, registry).OrderBy(n => n, StringComparer.Ordinal).ToArray();

    private static HashSet<string> FindAvailableVariables(IReadOnlyList<XyrWorkflowStep> steps,
        Guid before, XyrWorkflowRegistry registry)
    {
        var definitions = registry.Instructions.ToDictionary(i => i.Id, StringComparer.Ordinal);
        var names = new HashSet<string>(StringComparer.Ordinal);
        if (!WalkVariables(steps, before, definitions, names))
            throw new ArgumentException("未找到指令。", nameof(before));
        return names;
    }

    private static void CollectNames(IReadOnlyList<XyrWorkflowStep> steps, string kind, bool variables,
        IReadOnlyDictionary<string, XyrWorkflowInstruction> definitions, HashSet<string> names)
    {
        foreach (var step in steps)
        {
            if (variables && definitions.TryGetValue(step.InstructionId, out var instruction))
                AddVariableNames(step, instruction, names);
            else if (!variables && step.InstructionId == kind) AddName(step, "name", names);
            CollectNames(step.Then ?? [], kind, variables, definitions, names);
            CollectNames(step.Else ?? [], kind, variables, definitions, names);
        }
    }

    private static bool WalkVariables(IReadOnlyList<XyrWorkflowStep> steps, Guid before,
        IReadOnlyDictionary<string, XyrWorkflowInstruction> definitions, HashSet<string> names)
    {
        foreach (var step in steps)
        {
            if (step.Id == before) return true;
            if (definitions.TryGetValue(step.InstructionId, out var instruction))
                AddVariableNames(step, instruction, names);
            if (step.Then is null) continue;
            var yes = new HashSet<string>(names, StringComparer.Ordinal);
            var no = new HashSet<string>(names, StringComparer.Ordinal);
            if (WalkVariables(step.Then, before, definitions, yes))
            { names.Clear(); names.UnionWith(yes); return true; }
            if (WalkVariables(step.Else ?? [], before, definitions, no))
            { names.Clear(); names.UnionWith(no); return true; }
            yes.IntersectWith(no); names.UnionWith(yes);
        }
        return false;
    }

    private static void AddVariableNames(XyrWorkflowStep step, XyrWorkflowInstruction instruction,
        HashSet<string> names)
    {
        foreach (var parameter in instruction.Parameters)
            if (instruction.IsVariableTarget(parameter)) AddName(step, parameter.Id, names);
    }

    private static void AddName(XyrWorkflowStep step, string parameter, HashSet<string> names)
    {
        if (step.Arguments.TryGetValue(parameter, out var name) &&
            !string.IsNullOrWhiteSpace(name)) names.Add(name);
    }
}