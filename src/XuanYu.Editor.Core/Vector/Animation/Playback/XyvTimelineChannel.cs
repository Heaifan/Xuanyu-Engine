namespace XuanYu.Editor.Xyv;

public sealed record XyvTimelineChannel(int SourceIndex, string Target, string Attribute,
    double Begin, double End, double CycleEnd, IReadOnlyList<double> KeySeconds, IReadOnlyList<string> KeyValues, string Interpolation);