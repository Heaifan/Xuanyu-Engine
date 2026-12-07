namespace XuanYu.Core.Xyl;

public sealed record XylCompositeStep(Guid Id, Guid ModelId, string Name,
    IReadOnlyList<XylCompositeBinding> Bindings);