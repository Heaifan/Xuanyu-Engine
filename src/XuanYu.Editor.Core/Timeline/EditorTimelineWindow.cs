namespace XuanYu.Editor.Timeline;

public sealed partial class EditorTimelineWindow
{
    public int TickRate { get; }
    public decimal Start { get; private set; }
    public decimal Span { get; private set; }
    public long LiveTick { get; private set; }
    public long CursorTick { get; private set; }
    public bool IsFollowing { get; private set; } = true;

    public EditorTimelineWindow(int tickRate)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tickRate);
        TickRate = tickRate;
        Span = 60m * tickRate;
    }

    public void SetLiveTick(long tick)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tick);
        LiveTick = tick;
        if (IsFollowing) Follow();
    }

    public bool TrackPlayback(long? target)
    {
        if (target is long tick)
        {
            if (CursorTick == tick && !IsFollowing) return false;
            Locate(tick);
            return true;
        }
        bool changed = !IsFollowing || CursorTick != LiveTick;
        decimal start = Start;
        Follow();
        return changed || start != Start;
    }

    public void Follow()
    {
        IsFollowing = true;
        CursorTick = LiveTick;
        SetWindow(EditorTimelineFollow.CenteredStart((decimal)CursorTick, Span, long.MaxValue - Span), Span);
    }

    public void Locate(long tick)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tick);
        IsFollowing = false;
        CursorTick = tick;
        Reveal(tick);
    }

    public long TickAt(double fraction) => (long)decimal.Round(
        Start + Span * (decimal)Math.Clamp(fraction, 0, 1), 0, MidpointRounding.AwayFromZero);

    public double FractionAt(long tick) => (double)((tick - Start) / Span);

    public void Zoom(double factor, double fraction)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(factor);
        fraction = Math.Clamp(fraction, 0, 1);
        decimal anchor = Start + Span * (decimal)fraction;
        decimal next = (decimal)Math.Clamp((double)Span * factor, 1d, (double)long.MaxValue);
        IsFollowing = false;
        SetWindow(anchor - next * (decimal)fraction, next);
    }

    public void Pan(double fraction)
    {
        IsFollowing = false;
        SetWindow(Start + Span * (decimal)Math.Clamp(fraction, -10, 10), Span);
    }

    private void Reveal(long tick)
    {
        if (tick < Start || tick > Start + Span)
            SetWindow(tick - Span * .75m, Span);
    }

    private void SetWindow(decimal start, decimal span)
    {
        Span = Math.Clamp(span, 1m, (decimal)long.MaxValue);
        Start = Math.Clamp(start, 0m, long.MaxValue - Span);
        _navigationExtent = Math.Max(_navigationExtent, Start + Span);
    }
}