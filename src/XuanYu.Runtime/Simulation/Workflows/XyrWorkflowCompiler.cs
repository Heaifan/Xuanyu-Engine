using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

public static class XyrWorkflowCompiler
{
    public static XyrWorkflowProgram Compile(IReadOnlyList<XyrWorkflowStep> steps,
        XyrWorkflowRegistry registry)
    {
        var run = CompileBlock(steps, registry, []);
        int localCapacity = steps.Where(step => step.InstructionId == "set")
            .Select(step => step.Arguments.GetValueOrDefault("name"))
            .OfType<string>().Distinct(StringComparer.Ordinal).Count();
        return new(run, localCapacity);
    }

    private static Action<XyrWorkflowFrame> CompileBlock(IReadOnlyList<XyrWorkflowStep> steps,
        XyrWorkflowRegistry registry, HashSet<Guid> ids)
    {
        var actions = steps.Select(step => CompileStep(step, registry, ids)).ToArray();
        return frame =>
        {
            foreach (var action in actions) action(frame);
        };
    }

    private static Action<XyrWorkflowFrame> CompileStep(XyrWorkflowStep step,
        XyrWorkflowRegistry registry, HashSet<Guid> ids)
    {
        if (step.Id == Guid.Empty || !ids.Add(step.Id))
            throw new ArgumentException($"工作流步骤标识为空或重复：{step.Id}");
        var instruction = registry.Get(step.InstructionId);
        var args = CompileArguments(step, instruction, registry, ids);
        if (instruction.Prepare is { } prepare)
            instruction = instruction with { Execute = prepare(args) };
        Guid id = step.Id;
        return frame =>
        {
            if (frame.Trace is { } trace) trace.Execute(id, instruction, args, frame);
            else instruction.Execute(frame, args);
        };
    }

    private static XyrWorkflowArguments CompileArguments(XyrWorkflowStep step,
        XyrWorkflowInstruction instruction, XyrWorkflowRegistry registry, HashSet<Guid> ids)
    {
        if (step.Arguments.Count != instruction.Parameters.Count)
            throw new ArgumentException($"指令参数数量不匹配：{instruction.DisplayName}");
        if (!instruction.HasBranches && (step.Then is not null || step.Else is not null))
            throw new ArgumentException($"指令不支持分支：{instruction.DisplayName}");
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        var expressions = new Dictionary<string, XylExpression>(StringComparer.Ordinal);
        foreach (var parameter in instruction.Parameters)
        {
            if (!step.Arguments.TryGetValue(parameter.Id, out var value) || string.IsNullOrWhiteSpace(value))
                throw new ArgumentException($"指令参数缺失或为空：{instruction.DisplayName}/{parameter.DisplayName}");
            if (parameter.Kind == XyrWorkflowParameterKind.Name) names.Add(parameter.Id, value);
            else expressions.Add(parameter.Id, XylExpression.Parse(value));
        }
        return new(names, expressions, CompileBlock(step.Then ?? [], registry, ids),
            CompileBlock(step.Else ?? [], registry, ids));
    }
}