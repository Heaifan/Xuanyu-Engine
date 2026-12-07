namespace XuanYu.Editor.Xyl;

public sealed record XylMathWirePort(string Label, IReadOnlyList<string> Dependencies,
    string? Variable = null, int Argument = -1, bool? IsBoolean = null);