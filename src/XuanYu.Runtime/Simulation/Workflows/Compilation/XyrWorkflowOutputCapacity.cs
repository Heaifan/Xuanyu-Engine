namespace XuanYu.Runtime;

internal static class XyrWorkflowOutputCapacity
{
    internal static (int? Exact, int Initial) Determine(IReadOnlyList<XyrWorkflowStep> steps)
    {
        if (!TryCollect(steps, out var names, out bool exact)) return (null, 0);
        int count = names?.Count ?? 0;
        return (exact ? count : null, count);
    }

    private static bool TryCollect(IReadOnlyList<XyrWorkflowStep>? steps,
        out HashSet<string>? names, out bool exact)
    {
        names = null;
        exact = true;
        if (steps is null) return true;
        foreach (var step in steps)
        {
            switch (step.InstructionId)
            {
                case "set":
                    break;
                case "output":
                    (names ??= new(StringComparer.Ordinal)).Add(step.Arguments["name"]);
                    break;
                case "if":
                    if (!TryCollect(step.Then, out var yes, out bool yesExact) ||
                        !TryCollect(step.Else, out var no, out bool noExact)) return false;
                    MergeBranch(yes, no, yesExact && noExact, ref names, ref exact);
                    break;
                default:
                    // 扩展积木未声明输出行为时，不推导容量或移交所有权。
                    return false;
            }
        }
        return true;
    }

    private static void MergeBranch(HashSet<string>? yes, HashSet<string>? no, bool bothExact,
        ref HashSet<string>? names, ref bool exact)
    {
        bool same = yes is null ? no is null : no is not null && yes.SetEquals(no);
        exact &= bothExact && same;
        // 顺序执行取并集，分支只保留两侧都保证写入的键。
        if (yes is null || no is null) return;
        if (!same) yes.IntersectWith(no);
        if (yes.Count == 0) return;
        if (names is null) names = yes;
        else names.UnionWith(yes);
    }
}
