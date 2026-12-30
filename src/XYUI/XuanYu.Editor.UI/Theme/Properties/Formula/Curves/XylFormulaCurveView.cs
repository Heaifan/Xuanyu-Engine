using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed class XylFormulaCurveView : Control
{
    private readonly IReadOnlyList<XylCurveSample> _samples;
    private readonly bool _discrete;

    private XylFormulaCurveView(IReadOnlyList<XylCurveSample> samples, bool discrete)
    {
        _samples = samples;
        _discrete = discrete;
        MinWidth = 72;
        MinHeight = 38;
        ClipToBounds = true;
    }

    internal static XylFormulaCurveView ForFunction(XylFormulaFunction function)
    {
        string[] parameters = function.Signature[(function.Name.Length + 1)..^1]
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        bool discrete = parameters[0] is "k" or "n";
        double minimum = parameters[0] == "p" ? 0.001 : discrete ? 0 : -5;
        double maximum = parameters[0] == "p" ? 0.999 : discrete ? 20 : 5;
        string arguments = string.Join(", ", parameters.Select((parameter, index) =>
            index == 0 ? "curveX" : DefaultArgument(parameter)));
        string source = function.Name + "(" + arguments + ")";
        var samples = XylCurveSampler.Sample(XylExpression.Parse(source),
            new Dictionary<string, XylValue>(), "curveX", minimum, maximum, discrete ? 21 : 81);
        return new XylFormulaCurveView(samples, discrete);
    }

    internal static XylFormulaCurveView ForExpression(IReadOnlyList<XylCurveSample> samples) =>
        new(samples, false);

    private static string DefaultArgument(string parameter) => parameter switch
    {
        "mean" or "min" or "a" or "edge" or "y" => "0",
        "sigma" or "length" or "m" or "b" or "x" => "1",
        "p" => "0.5",
        "n" => "10",
        "k" => "2",
        "lambda" => "2",
        _ => "1"
    };

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        double width = Bounds.Width, height = Bounds.Height;
        if (width <= 4 || height <= 4) return;
        double left = 2, right = width - 2, top = 3, bottom = height - 3;
        var valid = _samples.Where(sample => sample.Y.HasValue).ToArray();
        if (valid.Length == 0) return;
        double minY = Math.Min(0, valid.Min(sample => sample.Y!.Value));
        double maxY = Math.Max(0, valid.Max(sample => sample.Y!.Value));
        if (Math.Abs(maxY - minY) < 1e-12) { minY -= 1; maxY += 1; }
        double X(int index) => left + (right - left) * index / Math.Max(1, _samples.Count - 1);
        double Y(double value) => bottom - (value - minY) / (maxY - minY) * (bottom - top);
        var axis = new Pen(EditorTheme.Border, 1);
        context.DrawLine(axis, new Point(left, Y(0)), new Point(right, Y(0)));
        var pen = new Pen(EditorTheme.Accent, 1.6);
        Point? previous = null;
        for (int i = 0; i < _samples.Count; i++)
        {
            if (_samples[i].Y is not double value) { previous = null; continue; }
            double x = X(i), y = Y(value);
            if (_discrete)
                context.DrawRectangle(EditorTheme.Accent, null, new Rect(x - 1.5, y, 3, Math.Max(1, Y(0) - y)));
            else if (previous is Point point)
                context.DrawLine(pen, point, new Point(x, y));
            previous = new Point(x, y);
        }
    }
}
