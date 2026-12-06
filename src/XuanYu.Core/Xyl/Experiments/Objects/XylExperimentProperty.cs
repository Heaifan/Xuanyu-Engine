namespace XuanYu.Core.Xyl;

public sealed record XylExperimentProperty(Guid Id, string Name, XylValue Value,
    string Unit = "", string Description = "");