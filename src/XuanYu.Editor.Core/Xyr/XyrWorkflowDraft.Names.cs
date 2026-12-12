using XuanYu.Runtime;

namespace XuanYu.Editor.Xyr;

public sealed partial class XyrWorkflowDraft
{
    private static readonly HashSet<string> Writers = XyrWorkflowRegistry.CreateDefault().Instructions
        .Where(i => i.WritesVariable).Select(i => i.Id).ToHashSet(StringComparer.Ordinal);

    public IReadOnlyList<string> AssignedNames(string instructionId)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        CollectNames(Steps, instructionId, names);
        return names.OrderBy(n => n, StringComparer.Ordinal).ToArray();
    }

    public IReadOnlyList<string> AvailableVariables(Guid before)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        if (!WalkVariables(Steps, before, names)) throw new ArgumentException("未找到指令。", nameof(before));
        return names.OrderBy(n => n, StringComparer.Ordinal).ToArray();
    }

    private static void CollectNames(IReadOnlyList<XyrWorkflowStep> steps, string kind, HashSet<string> names)
    {
        foreach (var step in steps)
        {
            if (step.InstructionId == kind || (Writers.Contains(kind) && Writers.Contains(step.InstructionId)))
                AddName(step, names);
            CollectNames(step.Then ?? [], kind, names);
            CollectNames(step.Else ?? [], kind, names);
        }
    }

    private static bool WalkVariables(IReadOnlyList<XyrWorkflowStep> steps, Guid before, HashSet<string> names)
    {
        foreach (var step in steps)
        {
            if (step.Id == before) return true;
            if (Writers.Contains(step.InstructionId)) AddName(step, names);
            if (step.Then is null) continue;
            var yes = new HashSet<string>(names, StringComparer.Ordinal);
            var no = new HashSet<string>(names, StringComparer.Ordinal);
            if (WalkVariables(step.Then, before, yes))
            { names.Clear(); names.UnionWith(yes); return true; }
            if (WalkVariables(step.Else ?? [], before, no))
            { names.Clear(); names.UnionWith(no); return true; }
            yes.IntersectWith(no); names.UnionWith(yes);
        }
        return false;
    }

    private static void AddName(XyrWorkflowStep step, HashSet<string> names)
    {
        if (step.Arguments.TryGetValue("name", out var name) &&
            !string.IsNullOrWhiteSpace(name)) names.Add(name);
    }
}