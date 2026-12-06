namespace XuanYu.Editor.Xya;

public sealed record XylWorkspaceState(Guid[] Loaded, Guid[] Expanded, Guid? Selected, Guid? Property,
    int ViewMode = 1, double LeftWidth = 242, double RightWidth = 330);