namespace XuanYu.Runtime;

public sealed record XyrWorkflowStep(
    string InstructionId,
    IReadOnlyDictionary<string, string> Arguments,
    IReadOnlyList<XyrWorkflowStep>? Then = null,
    IReadOnlyList<XyrWorkflowStep>? Else = null)
{
    [System.Text.Json.Serialization.JsonRequired]
    public Guid Id { get; init; } = Guid.NewGuid();
    public string? Comment { get; init; }
}