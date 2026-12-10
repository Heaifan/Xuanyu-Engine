namespace XuanYu.Editor.Timeline;

public sealed partial class EditorTimelineWindow
{
    private decimal _navigationExtent;
    private long _contentEnd;
    public void SetContentEnd(long tick)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tick);
        _contentEnd = tick;
    }
    public decimal NavigationExtent => Math.Max(_navigationExtent,
        Math.Max(60m * TickRate, Math.Max(_contentEnd, Math.Max(Start + Span, Math.Max(LiveTick, CursorTick)))));

    public void ScrollTo(double fraction)
    {
        _navigationExtent = NavigationExtent;
        IsFollowing = false;
        SetWindow((_navigationExtent - Span) * (decimal)Math.Clamp(fraction, 0, 1), Span);
    }

    public void Fit()
    {
        IsFollowing = false;
        _navigationExtent = Math.Max(60m * TickRate, Math.Max(_contentEnd, Math.Max(LiveTick, CursorTick)));
        SetWindow(0, _navigationExtent);
    }
}