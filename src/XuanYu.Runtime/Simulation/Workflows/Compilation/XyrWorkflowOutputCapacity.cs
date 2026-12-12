namespace XuanYu.Runtime;

internal static class XyrWorkflowOutputCapacity
{
    internal static int? Determine(IReadOnlyList<XyrWorkflowStep> steps)
    {
        HashSet<string>? names = null;
        return TryCollect(steps, ref names) ? names?.Count ?? 0 : null;
    }

    private static bool TryCollect(IReadOnlyList<XyrWorkflowStep>? steps, ref HashSet<string>? names)
    {
        if (steps is null) return true;
        foreach (var step in steps)
        {
            if (step.InstructionId == "output")
                (names ??= new(StringComparer.Ordinal)).Add(step.Arguments["name"]);
            else if (step.InstructionId == "if")
            {
                HashSet<string>? yes = null, no = null;
                if (!TryCollect(step.Then, ref yes) || !TryCollect(step.Else, ref no)) return false;
                if (yes is null && no is null) continue;
                // 只接受两条分支保证同一键集合的情形；不假定动态分支命中。
                if (yes is null || no is null || !yes.SetEquals(no)) return false;
                if (names is null) names = yes;
                else names.UnionWith(yes);
            }
        }
        return true;
    }
}
