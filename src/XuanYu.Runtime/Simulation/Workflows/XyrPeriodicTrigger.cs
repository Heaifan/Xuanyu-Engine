using System.Globalization;

namespace XuanYu.Runtime;

public sealed record XyrPeriodicTrigger(int PeriodTicks, int Order)
{
    public const string InstructionId = "trigger.periodic";

    public static XyrPeriodicTrigger? Read(IReadOnlyList<XyrWorkflowStep> steps)
    {
        if (steps.Count == 0 || steps[0].InstructionId != InstructionId) return null;
        var step = steps[0];
        if (step.Id == Guid.Empty || step.Then is not null || step.Else is not null ||
            step.Arguments.Count != 2 || !TryInteger(step, "periodTicks", out int period) ||
            period <= 0 || !TryInteger(step, "order", out int order))
            throw new ArgumentException("周期触发需要有效标识、正整数周期和整数顺序，且不能包含分支。");
        return new(period, order);
    }

    internal static IReadOnlyList<XyrWorkflowStep> Body(IReadOnlyList<XyrWorkflowStep> steps) =>
        steps.Count > 0 && steps[0].InstructionId == InstructionId ? steps.Skip(1).ToArray() : steps;

    private static bool TryInteger(XyrWorkflowStep step, string key, out int value) =>
        int.TryParse(step.Arguments.GetValueOrDefault(key), NumberStyles.Integer,
            CultureInfo.InvariantCulture, out value);
}