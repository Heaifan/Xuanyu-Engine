namespace XuanYu.Runtime;

public readonly record struct XyrEvent<T>(
    long Sequence,
    long Tick,
    Guid? SourceId,
    T Data) where T : notnull;