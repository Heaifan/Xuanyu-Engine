namespace XuanYu.Runtime;

public sealed record XyrRandomState(ulong Seed, IReadOnlyDictionary<string, ulong> Streams);