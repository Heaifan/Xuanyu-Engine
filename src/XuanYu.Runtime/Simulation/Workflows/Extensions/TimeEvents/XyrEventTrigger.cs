namespace XuanYu.Runtime;

public sealed record XyrEventTrigger(string EventType)
{
    public const string InstructionId = "trigger.event";

    public static XyrEventTrigger? Read(IReadOnlyList<XyrWorkflowStep> steps)
    {
        if (steps.Count == 0 || steps[0].InstructionId != InstructionId) return null;
        var step = steps[0];
        if (step.Id == Guid.Empty || step.Then is not null || step.Else is not null ||
            step.Arguments.Count != 1 || !step.Arguments.TryGetValue("eventType", out var type) ||
            string.IsNullOrWhiteSpace(type))
            throw new ArgumentException("事件触发需要有效事件类型，且不能包含分支。");
        return new(type);
    }

    internal static bool IsEntry(string id) => id is InstructionId or XyrPeriodicTrigger.InstructionId;

    internal static IReadOnlyList<XyrWorkflowStep> Body(IReadOnlyList<XyrWorkflowStep> steps) =>
        steps.Count > 0 && IsEntry(steps[0].InstructionId) ? steps.Skip(1).ToArray() : steps;
}