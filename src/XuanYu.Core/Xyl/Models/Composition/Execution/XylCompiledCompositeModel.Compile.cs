namespace XuanYu.Core.Xyl;

public sealed partial class XylCompiledCompositeModel
{
    public static XylCompiledCompositeModel Compile(XylCompositeDefinition definition,
        Func<Guid, IXylExecutableModel?> resolveModel) => CompileCore(definition, resolveModel, true);

    public static void ValidateDraft(XylCompositeDefinition definition, Func<Guid, IXylExecutableModel?> resolveModel) =>
        _ = CompileCore(definition, resolveModel, false);

    private static XylCompiledCompositeModel CompileCore(XylCompositeDefinition definition,
        Func<Guid, IXylExecutableModel?> resolveModel, bool complete)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(resolveModel);
        if (string.IsNullOrWhiteSpace(definition.Name))
            throw new XylModelException("复合模型名称不能为空。");
        if (definition.Parameters is null || definition.Steps is null || definition.Outputs is null ||
            (complete && (definition.Steps.Count == 0 || definition.Outputs.Count == 0)))
            throw new XylModelException("复合模型必须定义参数列表、子模型及输出。");
        var names = new HashSet<string>(StringComparer.Ordinal);
        var parameters = definition.Parameters.ToArray();
        var outputs = definition.Outputs.ToArray();
        var defaults = XylModelContract.CompileParameters(parameters, names);
        var steps = ResolveSteps(definition.Steps, resolveModel);
        foreach (var step in steps.Values) ValidateBindings(step, defaults, steps);
        var ports = CompilePorts(outputs, names, defaults, steps);
        var ordered = OrderSteps(steps);
        var snapshot = definition with
        {
            Parameters = Array.AsReadOnly(parameters),
            Steps = Array.AsReadOnly(definition.Steps.Select(s => steps[s.Id].Definition).ToArray()),
            Outputs = Array.AsReadOnly(outputs)
        };
        return new XylCompiledCompositeModel(snapshot, defaults, ordered, ports);
    }

    private static Dictionary<Guid, CompiledStep> ResolveSteps(IReadOnlyList<XylCompositeStep> definitions,
        Func<Guid, IXylExecutableModel?> resolveModel)
    {
        var steps = new Dictionary<Guid, CompiledStep>(definitions.Count);
        foreach (var step in definitions)
        {
            if (step is null || step.Id == Guid.Empty ||
                string.IsNullOrWhiteSpace(step.Name) || step.Bindings is null)
                throw new XylModelException("子模型必须包含实例 GUID、名称及连接列表。");
            if (steps.ContainsKey(step.Id))
                throw new XylModelException($"重复的子模型实例 GUID：{step.Id}");
            var model = step.ResolveModel(resolveModel);
            var snapshot = step with
            {
                Bindings = Array.AsReadOnly(step.Bindings.ToArray()),
                InlineFormula = step.InlineFormula is null ? null : ((XylCompiledModel)model).Definition
            };
            steps.Add(step.Id, new CompiledStep(snapshot, model));
        }
        return steps;
    }
}