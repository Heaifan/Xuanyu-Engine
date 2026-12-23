using System.Globalization;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private static int ModeOf(XylExperimentInput input) => input switch
    {
        XylExperimentInput.Fixed => 1, XylExperimentInput.Bound => 2, XylExperimentInput.Range => 3,
        XylExperimentInput.Sequence => 4, XylExperimentInput.Uniform => 5, _ => 0
    };
    private static string NumberText(double value) => value.ToString("R", CultureInfo.InvariantCulture);
    private static string InputText(XylExperimentInput input, XylModelParameter parameter) => input switch
    {
        XylExperimentInput.Fixed f => XylEditRow.FormatValue(f.Value),
        XylExperimentInput.Range r => string.Join("; ", NumberText(r.Start), NumberText(r.End), NumberText(r.Step)),
        XylExperimentInput.Sequence s => string.Join("; ", s.Values.Select(XylEditRow.FormatValue)),
        XylExperimentInput.Uniform u => string.Join("; ", NumberText(u.Minimum), NumberText(u.Maximum)),
        _ => XylEditRow.FormatValue(parameter.DefaultValue)
    };
    private static double ParseNumber(string text) => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
    private static XylValue ParseValue(string text, bool boolean) => boolean ? XylValue.FromBoolean(bool.Parse(text)) : XylValue.FromNumber(ParseNumber(text));
    private static XylExperimentInput ParseInput(int mode, string text, bool boolean)
    {
        if (mode == 0) return new XylExperimentInput.Default();
        if (mode == 1) return new XylExperimentInput.Fixed(ParseValue(text, boolean));
        string[] parts = text.Split(';', StringSplitOptions.TrimEntries);
        if (mode == 4) return new XylExperimentInput.Sequence(parts.Select(p => ParseValue(p, boolean)).ToArray());
        if (boolean) throw new FormatException("布尔参数不支持数值扫描或均匀随机。");
        return mode switch
        {
            3 when parts.Length == 3 => new XylExperimentInput.Range(ParseNumber(parts[0]), ParseNumber(parts[1]), ParseNumber(parts[2])),
            5 when parts.Length == 2 => new XylExperimentInput.Uniform(ParseNumber(parts[0]), ParseNumber(parts[1])),
            _ => throw new FormatException("扫描：起点;终点;步长；序列：值;值；随机：最小值;最大值。")
        };
    }
}