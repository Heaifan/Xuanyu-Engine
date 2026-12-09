using System.Xml.Linq;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public static partial class XylExperimentReport
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";
    private const int ChartWidth = 810;

    public static string SvgSummary(XylExperimentAsset asset)
    {
        var root = new XElement(Svg + "svg", A("width", ChartWidth), new XElement(Svg + "title", "XYLab 均值对照总览"));
        int top = 12;
        foreach (var record in Records(asset))
        {
            root.Add(SvgText(10, top + 16, record.Info.Name, 15)); top += 30;
            var report = XylExperimentStatistics.Calculate(record.Result);
            foreach (var groups in report.Groups.GroupBy(g => g.ModelId))
                foreach (string output in groups.SelectMany(g => g.Numeric).Select(n => n.Name).Distinct(StringComparer.Ordinal))
                    if (MeanChart(record.Configuration, groups.ToArray(), output) is { } chart)
                    {
                        chart.SetAttributeValue("y", top); root.Add(chart);
                        top += (int)chart.Attribute("height")! + 10;
                    }
        }
        if (top == 12) { root.Add(SvgText(10, 30, "尚无运行结果", 14)); top = 50; }
        root.SetAttributeValue("height", top + 8);
        root.SetAttributeValue("viewBox", $"0 0 {ChartWidth} {top + 8}");
        root.AddFirst(new XElement(Svg + "rect", A("width", ChartWidth), A("height", top + 8), A("fill", "white")));
        return root.ToString();
    }

    private static XElement? MeanChart(XylExperimentSessionState state, XylExperimentGroupStatistics[] groups, string output)
    {
        var values = groups.Select(g => (Group: g, Value: g.Numeric.FirstOrDefault(n => n.Name == output)))
            .Where(p => p.Value is not null && double.IsFinite(p.Value.Mean)).ToArray();
        if (values.Length == 0) return null;
        double minimum = Math.Min(0, values.Min(p => p.Value!.Mean)), maximum = Math.Max(0, values.Max(p => p.Value!.Mean));
        double scale = Math.Max(1, Math.Max(Math.Abs(minimum), Math.Abs(maximum)));
        double low = minimum / scale, high = maximum / scale;
        double X(double value) => 260 + 360 * (high == low ? 0 : (value / scale - low) / (high - low));
        var model = Model(state, groups[0].ModelId);
        string title = model.Name + " · " + OutputLabel(state, model.InstanceId, output);
        int height = 48 + 32 * values.Length;
        var chart = new XElement(Svg + "svg", A("width", ChartWidth), A("height", height), A("viewBox", $"0 0 {ChartWidth} {height}"),
            new XElement(Svg + "rect", A("width", ChartWidth), A("height", height), A("fill", "#f6f8fb")),
            SvgText(8, 19, title, 14), new XElement(Svg + "line", A("x1", X(0)), A("x2", X(0)), A("y1", 28), A("y2", height - 8), A("stroke", "#64748b")));
        for (int i = 0; i < values.Length; i++)
        {
            var (group, value) = values[i]; int y = 30 + i * 32; double x = X(value!.Mean);
            string label = $"#{group.CaseIndex + 1} {ObjectName(state, group.ObjectId)}";
            chart.Add(SvgText(8, y + 15, label.Length > 26 ? label[..25] + "…" : label, 13),
                new XElement(Svg + "rect", A("x", Math.Min(X(0), x)), A("y", y), A("width", Math.Abs(x - X(0))), A("height", 19), A("fill", "#3979bc")),
                SvgText(635, y + 15, value.Mean.ToString("G6", System.Globalization.CultureInfo.InvariantCulture), 12));
        }
        return chart;
    }

    private static string OutputLabel(XylExperimentSessionState state, Guid model, string name)
    {
        string unit = Model(state, model).Model.OutputPorts.First(p => p.Name == name).Unit;
        return string.IsNullOrWhiteSpace(unit) ? name : $"{name} ({unit})";
    }
    private static XElement SvgText(double x, double y, string value, int size) => new(Svg + "text", A("x", x), A("y", y),
        A("font-size", size), A("font-family", "sans-serif"), A("fill", "#253449"), value);
    private static XAttribute A(string name, object value) => new(name, value);
}