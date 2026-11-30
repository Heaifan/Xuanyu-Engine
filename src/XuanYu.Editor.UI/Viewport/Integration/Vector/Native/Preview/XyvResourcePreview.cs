using System.Globalization;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Media;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal static class XyvResourcePreview
{
    public static IBrush? Gradient(XElement root, XyvAnimationInfo info)
    {
        if (info.TargetPath is not { } path) return null;
        var target = root;
        foreach (string part in path.Split('/', StringSplitOptions.RemoveEmptyEntries))
            target = target.Elements().ElementAt(int.Parse(part, CultureInfo.InvariantCulture));
        var gradient = target.AncestorsAndSelf().FirstOrDefault(e => e.Name.LocalName is "linearGradient" or "radialGradient");
        if (gradient is null) return null;
        var stops = new GradientStops();
        foreach (var stop in gradient.Elements().Where(e => e.Name.LocalName == "stop"))
        {
            string value = (string?)stop.Attribute("stop-color") ?? "black";
            if (!Color.TryParse(value, out var color)) return null;
            double offset = Fraction((string?)stop.Attribute("offset") ?? "0");
            double opacity = Fraction((string?)stop.Attribute("stop-opacity") ?? "1");
            stops.Add(new GradientStop(Color.FromArgb((byte)Math.Round(color.A * opacity), color.R, color.G, color.B), offset));
        }
        if (stops.Count == 0) return null;
        if (stops.All(s => s.Color.A == 0))
            foreach (var stop in stops) stop.Color = Color.FromArgb(255, stop.Color.R, stop.Color.G, stop.Color.B);
        return gradient.Name.LocalName == "radialGradient"
            ? new RadialGradientBrush { GradientStops = stops }
            : new LinearGradientBrush { StartPoint = new RelativePoint(0, .5, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, .5, RelativeUnit.Relative), GradientStops = stops };
    }
    private static double Fraction(string raw)
    {
        bool percent = raw.EndsWith('%');
        return double.TryParse(percent ? raw[..^1] : raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) && double.IsFinite(value)
            ? Math.Clamp(value / (percent ? 100 : 1), 0, 1) : 0;
    }
}