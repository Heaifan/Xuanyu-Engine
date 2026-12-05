namespace XuanYu.Core.Xyl;

public sealed record XylModelParameter(string Name, XylValue DefaultValue,
    string Unit = "", string Description = "");