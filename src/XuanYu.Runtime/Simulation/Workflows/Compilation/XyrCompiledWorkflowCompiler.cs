using System.Linq.Expressions;
using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

public static class XyrCompiledWorkflowCompiler
{
    public static XyrCompiledWorkflowProgram Compile(IReadOnlyList<XyrWorkflowStep> steps) =>
        CompileCore(steps, false);

    public static XyrCompiledWorkflowProgram CompilePartitioned(IReadOnlyList<XyrWorkflowStep> steps) =>
        CompileCore(steps, true);

    private static XyrCompiledWorkflowProgram CompileCore(IReadOnlyList<XyrWorkflowStep> steps,
        bool partition)
    {
        var interpreted = XyrWorkflowCompiler.Compile(steps, XyrWorkflowRegistry.CreateDefault());
        return CompileValidated(steps, interpreted, partition);
    }

    internal static XyrCompiledWorkflowProgram CompileValidated(IReadOnlyList<XyrWorkflowStep> steps,
        XyrWorkflowProgram interpreted, bool partition)
    {
        var builder = new XyrCompiledWorkflowBuilder(partition);
        var body = builder.BuildBlock(steps);
        var run = Expression.Lambda<Action<XyrVariableSlots, Dictionary<string, XylValue>>>(
            body, builder.Slots, builder.Outputs).Compile();
        var capacity = XyrWorkflowOutputCapacity.Determine(steps);
        return new XyrCompiledWorkflowProgram(builder.CreateLayout(), run, interpreted,
            capacity.Exact, capacity.Initial);
    }
}