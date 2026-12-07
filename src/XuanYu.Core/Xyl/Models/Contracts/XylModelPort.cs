namespace XuanYu.Core.Xyl;

public sealed record XylModelPort(string Name, bool IsBoolean,
    string Unit = "", string Description = "");