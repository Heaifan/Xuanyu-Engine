namespace XuanYu.Core.Xyl;

public sealed partial class XylCompiledCompositeModel
{
    private static CompiledStep[] OrderSteps(Dictionary<Guid, CompiledStep> steps) =>
        XylDependencyOrder.Sort(steps,
            step => step.Definition.Bindings.Where(b => b.Source.StepId.HasValue)
                .Select(b => b.Source.StepId!.Value),
            step => $"检测到子模型循环依赖：{step.Definition.Name}");
}