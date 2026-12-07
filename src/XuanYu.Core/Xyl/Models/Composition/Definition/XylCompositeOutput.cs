namespace XuanYu.Core.Xyl;

public sealed record XylCompositeOutput(string Name, XylCompositeSource Source,
    string Unit = "", string Description = "");