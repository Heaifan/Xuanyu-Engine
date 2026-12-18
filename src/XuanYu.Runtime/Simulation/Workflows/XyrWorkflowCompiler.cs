using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

public static class XyrWorkflowCompiler
{
    public static XyrWorkflowProgram Compile(IReadOnlyList<XyrWorkflowStep> steps,
        XyrWorkflowRegistry registry)
    {
        var prepared = new Dictionary<Guid, XyrWorkflowInstruction>();
        var ids = new HashSet<Guid>();
        if (XyrPeriodicTrigger.Read(steps) is not null || XyrEventTrigger.Read(steps) is not null)
        {
            registry.Get(steps[0].InstructionId);
            ids.Add(steps[0].Id);
            steps = XyrEventTrigger.Body(steps);
        }
        var run = CompileBlock(steps, registry, ids, prepared);
        int localCapacity = steps.Where(step => step.InstructionId == "set")
            .Select(step => step.Arguments.GetValueOrDefault("name"))
            .OfType<string>().Distinct(StringComparer.Ordinal).Count();
        return new(run, localCapacity, prepared);
    }

    private static Action<XyrWorkflowFrame> CompileBlock(IReadOnlyList<XyrWorkflowStep> steps,
        XyrWorkflowRegistry registry, HashSet<Guid> ids,
        Dictionary<Guid, XyrWorkflowInstruction> prepared)
    {
        var actions = steps.Select(step => CompileStep(step, registry, ids, prepared)).ToArray();
        return frame =>
        {
            foreach (var action in actions) action(frame);
        };
    }

    private static Action<XyrWorkflowFrame> CompileStep(XyrWorkflowStep step,
        XyrWorkflowRegistry registry, HashSet<Guid> ids,
        Dictionary<Guid, XyrWorkflowInstruction> prepared)
    {
        if (step.Id == Guid.Empty || !ids.Add(step.Id))
            throw new ArgumentException($"工作流步骤标识为空或重复：{step.Id}");
        if (XyrEventTrigger.IsEntry(step.InstructionId))
            throw new ArgumentException("触发声明只能位于工作流顶层首位，且只能出现一次。");
        var instruction = registry.Get(step.InstructionId);
        var args = CompileArguments(step, instruction, registry, ids, prepared);
        if (instruction.Prepare is { } prepare)
        {
            var binding = prepare(args);
            instruction = instruction with { Execute = binding.Execute, Compile = binding.Compile, Prepare = null };
            prepared.Add(step.Id, instruction);
        }
        Guid id = step.Id;
        return frame =>
        {
            if (frame.Trace is { } trace) trace.Execute(id, instruction, args, frame);
            else instruction.Execute(frame, args);
        };
    }

    private static XyrWorkflowArguments CompileArguments(XyrWorkflowStep step,
        XyrWorkflowInstruction instruction, XyrWorkflowRegistry registry, HashSet<Guid> ids,
        Dictionary<Guid, XyrWorkflowInstruction> prepared)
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
        return new(names, expressions, CompileBlock(step.Then ?? [], registry, ids, prepared),
            CompileBlock(step.Else ?? [], registry, ids, prepared));
    }
}