namespace XuanYu.Core.Xyl;

public sealed record XylModelOutput(string Name, string Expression,
    bool IsBoolean = false, string Unit = "", string Description = "");