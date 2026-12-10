namespace XuanYu.Runtime;

public readonly record struct XyrScheduledEvent(
    long Id,
    long DueTick,
    Guid? SourceId,
    Type EventType);