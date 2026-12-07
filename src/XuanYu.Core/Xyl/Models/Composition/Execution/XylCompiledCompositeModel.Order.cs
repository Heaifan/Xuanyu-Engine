namespace XuanYu.Core.Xyl;

public sealed partial class XylCompiledCompositeModel
{
    private static CompiledStep[] OrderSteps(Dictionary<Guid, CompiledStep> steps)
    {
        var ordered = new List<CompiledStep>(steps.Count);
        var visiting = new HashSet<Guid>();
        var done = new HashSet<Guid>();
        foreach (var id in steps.Keys) Visit(id, steps, visiting, done, ordered);
        return ordered.ToArray();
    }

    private static void Visit(Guid id, Dictionary<Guid, CompiledStep> steps,
        HashSet<Guid> visiting, HashSet<Guid> done, List<CompiledStep> ordered)
    {
        if (done.Contains(id)) return;
        var step = steps[id];
        if (!visiting.Add(id))
            throw new XylModelException($"检测到子模型循环依赖：{step.Definition.Name}");
        foreach (var binding in step.Definition.Bindings)
            if (binding.Source.StepId is Guid dependency)
                Visit(dependency, steps, visiting, done, ordered);
        visiting.Remove(id);
        done.Add(id);
        ordered.Add(step);
    }
}