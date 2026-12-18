using System.Linq.Expressions;
using XuanYu.Core.Xyl;
using XuanYu.World;

namespace XuanYu.Runtime;

public static class XyrCompiledWorkflowCompiler
{
    public static XyrCompiledWorkflowProgram Compile(IReadOnlyList<XyrWorkflowStep> steps) =>
        CompileCore(steps, XyrWorkflowRegistry.CreateDefault(), false);

    public static XyrCompiledWorkflowProgram CompilePartitioned(IReadOnlyList<XyrWorkflowStep> steps) =>
        CompileCore(steps, XyrWorkflowRegistry.CreateDefault(), true);

    public static XyrCompiledWorkflowProgram Compile(IReadOnlyList<XyrWorkflowStep> steps, XyrWorkflowRegistry registry) =>
        CompileCore(steps, registry, false);

    public static XyrCompiledWorkflowProgram CompilePartitioned(IReadOnlyList<XyrWorkflowStep> steps, XyrWorkflowRegistry registry) =>
        CompileCore(steps, registry, true);

    private static XyrCompiledWorkflowProgram CompileCore(IReadOnlyList<XyrWorkflowStep> steps,
        XyrWorkflowRegistry registry, bool partition)
    {
        var interpreted = XyrWorkflowCompiler.Compile(steps, registry);
        return TryCompileValidated(steps, interpreted, registry, partition, out var reason)
            ?? throw new NotSupportedException(reason);
    }

    internal static XyrCompiledWorkflowProgram? TryCompileValidated(IReadOnlyList<XyrWorkflowStep> steps,
        XyrWorkflowProgram interpreted, XyrWorkflowRegistry registry, bool partition, out string? reason)
    {
        steps = XyrPeriodicTrigger.Body(steps);
        reason = UnsupportedStep(steps, registry, interpreted.PreparedInstructions);
        if (reason is not null) return null;
        var builder = new XyrCompiledWorkflowBuilder(partition, registry, interpreted.PreparedInstructions);
        var body = builder.BuildBlock(steps);
        var run = Expression.Lambda<Action<XyrVariableSlots, Dictionary<string, XylValue>, WorldScene>>(
            body, builder.Slots, builder.Outputs, builder.World).Compile();
        return new XyrCompiledWorkflowProgram(builder.CreateLayout(), run, interpreted,
            XyrWorkflowOutputCapacity.Determine(steps));
    }

    private static string? UnsupportedStep(IReadOnlyList<XyrWorkflowStep> steps, XyrWorkflowRegistry registry,
        IReadOnlyDictionary<Guid, XyrWorkflowInstruction> prepared)
    {
        foreach (var step in steps)
        {
            if (step.InstructionId is "set" or "if" or "output")
            {
                if (!registry.HasDefaultInstructions)
                    return $"步骤 {step.Id} 的 {step.InstructionId} 为自定义实现，不能套用内置编译逻辑。";
            }
            else
            {
                var instruction = prepared.GetValueOrDefault(step.Id) ?? registry.Get(step.InstructionId);
                if (instruction.HasBranches)
                    return $"步骤 {step.Id} 的 {instruction.Id} 使用未支持编译的自定义分支。";
                if (instruction.Compile is null)
                    return $"步骤 {step.Id} 的 {instruction.Id} 未提供编译发射器。";
            }
            if (step.Then is { } yes && UnsupportedStep(yes, registry, prepared) is { } a) return a;
            if (step.Else is { } no && UnsupportedStep(no, registry, prepared) is { } b) return b;
        }
        return null;
    }
}