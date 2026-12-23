namespace XuanYu.Core.Xyl;

public sealed record XylExperimentObject(Guid Id, string Name,
    IReadOnlyList<XylExperimentProperty> Properties, string Description = "")
{
    public Guid? XysTemplateId { get; init; }
}