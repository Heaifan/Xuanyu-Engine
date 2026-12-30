using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed class XylFormulaCurveView : Control
{
    private readonly IReadOnlyList<XylCurveSample> _samples;
    private readonly bool _discrete;
    private readonly bool _step;
    private readonly string? _placeholder;

    private XylFormulaCurveView(IReadOnlyList<XylCurveSample> samples, bool discrete, bool step = false, string? placeholder = null)
    {
        _samples = samples; _discrete = discrete; _step = step; _placeholder = placeholder;
        MinWidth = 72; MinHeight = 38; ClipToBounds = true;
    }

    internal static XylFormulaCurveView ForFunction(XylFormulaFunction function)
    {
        if (function.Name == "if") return new([], false, placeholder: "逻辑分支");
        string[] parameters = function.Signature[(function.Name.Length + 1)..^1]
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        int scan = function.Name switch { "lerp" or "inverseLerp" => 2, "step" => 1, _ => 0 };
        bool discrete = parameters[scan] is "k" or "n";
        double minimum = parameters[scan] == "p" ? 0.001 : discrete ? 0 : -5;
        double maximum = parameters[scan] == "p" ? 0.999 : discrete ? 20 : 5;
        string[] arguments = parameters.Select((parameter, index) =>
            index == scan ? "curveX" : DefaultArgument(function.Name, parameter)).ToArray();
        string source = function.Name + "(" + string.Join(", ", arguments) + ")";
        var samples = XylCurveSampler.Sample(XylExpression.Parse(source),
            new Dictionary<string, XylValue>(), "curveX", minimum, maximum, discrete ? 21 : 81);
        return new XylFormulaCurveView(samples, discrete, function.Name is "binomialCdf" or "poissonCdf");
    }

    internal static XylFormulaCurveView ForExpression(IReadOnlyList<XylCurveSample> samples) => new(samples, false);

    private static string DefaultArgument(string function, string parameter) => (function, parameter) switch
    {
        ("log", "b") => "2",
        (_, "mean" or "min" or "a" or "edge" or "y") => "0",
        (_, "sigma" or "length" or "m" or "b" or "x") => "1",
        (_, "p") => "0.5",
        (_, "n") => "10",
        (_, "k") => "2",
        (_, "lambda") => "2",
        _ => "1"
    };

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        double width = Bounds.Width, height = Bounds.Height;
        if (width <= 4 || height <= 4) return;
        if (_placeholder is not null)
        {
            context.DrawText(new FormattedText(_placeholder, System.Globalization.CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight, Typeface.Default, 9, EditorTheme.TextSub), new Point(2, 10));
            return;
        }
        double left = 2, right = width - 2, top = 3, bottom = height - 3;
        var valid = _samples.Where(sample => sample.Y.HasValue).ToArray();
        if (valid.Length == 0) return;
        double minY = Math.Min(0, valid.Min(sample => sample.Y!.Value));
        double maxY = Math.Max(0, valid.Max(sample => sample.Y!.Value));
        if (Math.Abs(maxY - minY) < 1e-12) { minY -= 1; maxY += 1; }
        double X(int index) => left + (right - left) * index / Math.Max(1, _samples.Count - 1);
        double Y(double value) => bottom - (value - minY) / (maxY - minY) * (bottom - top);
        double zero = Y(0);
        context.DrawLine(new Pen(EditorTheme.Border, 1), new Point(left, zero), new Point(right, zero));
        var pen = new Pen(EditorTheme.Accent, 1.6);
        Point? previous = null;
        for (int i = 0; i < _samples.Count; i++)
        {
            if (_samples[i].Y is not double value) { previous = null; continue; }
            double x = X(i), y = Y(value);
            if (_discrete)
                context.DrawRectangle(EditorTheme.Accent, null, new Rect(x - 1.5, Math.Min(y, zero), 3, Math.Max(1, Math.Abs(zero - y))));
            else if (previous is Point point)
            {
                if (_step) context.DrawLine(pen, point, new Point(x, point.Y));
                context.DrawLine(pen, _step ? new Point(x, point.Y) : point, new Point(x, y));
            }
            previous = new Point(x, y);
        }
    }
}
