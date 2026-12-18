using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.Xya;

public sealed record XylMathNodePosition(XylMathNodeKind Kind, string Name, double X, double Y);
public sealed record XylMathLayoutState(bool ShowGraph, XylMathNodePosition[] Nodes);