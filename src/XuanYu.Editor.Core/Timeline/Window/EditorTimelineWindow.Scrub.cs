namespace XuanYu.Editor.Timeline;

public sealed partial class EditorTimelineWindow
{
    public void ScrubAt(double fraction)
    {
        IsFollowing = false;
        CursorTick = TickAt(fraction);
    }

    public bool AdvanceScrubEdge(double fraction, double elapsed)
    {
        decimal next = EditorTimelineFollow.AdvanceEdge(Start, Span, long.MaxValue - Span, fraction, elapsed);
        if (next == Start) return false;
        SetWindow(next, Span);
        ScrubAt(fraction);
        return true;
    }
}