using System.Text.Json.Serialization;

namespace XuanYu.Editor.Xya;

public sealed record XylWorkspaceState(Guid[] Loaded, Guid[] Expanded, Guid? Selected, Guid? Property,
    int ViewMode = 1, double LeftWidth = 242, double RightWidth = 330)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<Guid, XylMathLayoutState>? MathLayouts { get; init; }
}