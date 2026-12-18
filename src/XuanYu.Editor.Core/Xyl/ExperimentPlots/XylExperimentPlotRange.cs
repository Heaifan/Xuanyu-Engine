namespace XuanYu.Editor.Xyl;

public readonly record struct XylExperimentPlotRange
{
    public double Start { get; }
    public double End { get; }
    public double Span => End - Start;
    public static XylExperimentPlotRange Full => new(0, 1);

    private XylExperimentPlotRange(double start, double end)
    { Start = start; End = end; }

    public double At(double fraction) => Start + fraction * Span;
    public double Fraction(double value) => (value - Start) / Span;

    public XylExperimentPlotRange Zoom(double anchor, double factor, double minimumSpan)
    {
        double position = Math.Clamp(anchor, 0, 1);
        double span = Math.Clamp(Span * factor, minimumSpan, 1);
        return Fit(At(position) - position * span, span);
    }

    public XylExperimentPlotRange Pan(double fraction) => Fit(Start + fraction * Span, Span);

    public XylExperimentPlotRange Select(double first, double last, double minimumSpan)
    {
        double a = At(Math.Clamp(Math.Min(first, last), 0, 1));
        double b = At(Math.Clamp(Math.Max(first, last), 0, 1));
        double span = Math.Max(b - a, minimumSpan);
        return Fit((a + b - span) / 2, span);
    }

    private static XylExperimentPlotRange Fit(double start, double span)
    {
        double left = Math.Clamp(start, 0, Math.Max(0, 1 - span));
        return new(left, Math.Min(1, left + span));
    }
}