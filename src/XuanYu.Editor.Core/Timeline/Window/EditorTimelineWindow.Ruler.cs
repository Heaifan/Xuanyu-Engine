using System.Globalization;

namespace XuanYu.Editor.Timeline;

public sealed partial class EditorTimelineWindow
{
    public decimal RulerStep(double pixels) => Math.Max(1m,
        decimal.Ceiling((decimal)EditorTimeRuler.Step((double)(Span / TickRate), pixels) * TickRate));

    public IEnumerable<long> RulerTicks(double pixels)
    {
        decimal step = RulerStep(pixels);
        decimal first = decimal.Ceiling(Start / step) * step;
        for (decimal tick = first; tick <= Start + Span; tick += step)
            yield return (long)tick;
    }

    public IEnumerable<long> MinorRulerTicks(double pixels)
    {
        decimal major = RulerStep(pixels);
        decimal minor = major % 5 == 0 ? major / 5 : major % 2 == 0 ? major / 2 : 0;
        if (minor < 1 || (double)(minor / Span) * pixels < 8) yield break;
        decimal first = decimal.Ceiling(Start / minor) * minor;
        for (decimal tick = first; tick <= Start + Span; tick += minor)
            if (tick % major != 0) yield return (long)tick;
    }

    public string SecondsLabel(long tick, bool precise = false) =>
        ((decimal)tick / TickRate).ToString(precise ? "0.000" : "0.######", CultureInfo.InvariantCulture) + "s";

    public string Label(long tick, bool showTick)
    {
        if (showTick) return $"Tick {tick.ToString(CultureInfo.InvariantCulture)}";
        long seconds = tick / TickRate;
        long days = seconds / 86400;
        string time = $"{seconds / 3600 % 24:00}:{seconds / 60 % 60:00}:{seconds % 60:00}";
        return days == 0 ? time : $"{days}d {time}";
    }

    public bool TryLocate(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        text = text.Trim();
        if (text.EndsWith("s", StringComparison.OrdinalIgnoreCase))
        {
            if (!decimal.TryParse(text[..^1], NumberStyles.Number, CultureInfo.InvariantCulture, out decimal seconds) ||
                seconds < 0 || seconds > long.MaxValue / (decimal)TickRate) return false;
            Locate((long)decimal.Round(seconds * TickRate, 0, MidpointRounding.AwayFromZero));
            return true;
        }
        if (text.StartsWith("Tick ", StringComparison.OrdinalIgnoreCase)) text = text[5..].Trim();
        if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long tick))
        {
            if (tick < 0) return false;
            Locate(tick);
            return true;
        }
        if (!TimeSpan.TryParseExact(text, "c", CultureInfo.InvariantCulture, out var elapsed) || elapsed < TimeSpan.Zero)
            return false;
        decimal value = decimal.Round((decimal)elapsed.Ticks * TickRate / TimeSpan.TicksPerSecond,
            0, MidpointRounding.AwayFromZero);
        if (value > long.MaxValue) return false;
        Locate((long)value);
        return true;
    }
}