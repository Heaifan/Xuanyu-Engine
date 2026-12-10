using XuanYu.Editor.Timeline;

namespace XuanYu.Editor.Xyv;

public static class XyvAnimationEdgeScroll
{
    public static double Advance(double start, double span, double duration, double fraction, double elapsed) =>
        span >= duration ? start : EditorTimelineFollow.AdvanceEdge(start, span, duration - span, fraction, elapsed);
}