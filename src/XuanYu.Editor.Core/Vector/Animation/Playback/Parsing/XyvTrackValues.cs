using System.Globalization;

namespace XuanYu.Editor.Xyv;

internal static class XyvTrackValues
{
    private const string Numbers = "opacity fill-opacity stroke-opacity stroke-width stroke-dashoffset x y cx cy r rx ry width height x1 y1 x2 y2 offset stdDeviation stop-opacity";
    internal static string[] Raw(XyvAnimationInfo info)
    {
        var a = info.Attributes;
        string[] raw = info.Kind == "set" ? [a.GetValueOrDefault("to", "")] :
            info.Values.Count != 0 ? info.Values.ToArray() :
            [a.GetValueOrDefault("from", ""), a.GetValueOrDefault("to", "")];
        if (raw.Any(string.IsNullOrWhiteSpace) || (info.Kind != "set" && raw.Length < 2))
            throw new InvalidDataException("需要显式 values 或 from/to；set 需要 to。");
        return raw;
    }
    internal static double[][] Read(XyvAnimationInfo info, string attribute, string? transform, out bool color)
    {
        color = attribute is "fill" or "stroke" or "stop-color";
        bool isColor = color;
        if (attribute == "visibility" && transform is null)
            return Raw(info).Select(v => new[] { Visibility(v) }).ToArray();
        if (transform is null && !color && !Numbers.Split(' ').Contains(attribute))
            throw new InvalidDataException($"暂不支持属性 {attribute} 的求值。");
        var values = Raw(info).Select(s => isColor ? ReadColor(s) : Vector(s)).ToArray();
        int n = values[0].Length;
        if (values.Any(v => v.Length != n)) throw new InvalidDataException("关键值维度不一致。");
        bool valid = transform switch
        {
            "translate" or "scale" => n is 1 or 2,
            "rotate" => n is 1 or 3,
            null => isColor ? n == 3 : n == 1,
            _ => false
        };
        if (!valid) throw new InvalidDataException("关键值维度或变换类型暂不支持。");
        return values;
    }
    private static double Visibility(string value) => value.Trim() switch
    {
        "visible" => 0, "hidden" => 1, "collapse" => 2,
        _ => throw new InvalidDataException("visibility 关键值暂支持 visible/hidden/collapse。")
    };
    internal static string FormatVisibility(double value) => value switch
    {
        0 => "visible", 1 => "hidden", 2 => "collapse",
        _ => throw new InvalidDataException("无效 visibility 关键值。")
    };
    internal static double[] Vector(string text) => text.Split([' ', '\t', '\r', '\n', ','],
        StringSplitOptions.RemoveEmptyEntries).Select(Number).ToArray();

    internal static double Number(string text)
    {
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double n) || !double.IsFinite(n))
            throw new InvalidDataException($"无效或暂不支持的数值：{text}。");
        return n;
    }

    private static double[] ReadColor(string text)
    {
        text = text.Trim();
        if (text.StartsWith('#') && text.Length == 4)
            text = "#" + string.Concat(text[1..].Select(c => new string(c, 2)));
        if (text.Length != 7 || text[0] != '#' ||
            !uint.TryParse(text[1..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint rgb))
            throw new InvalidDataException("颜色关键值暂仅支持 #RGB 与 #RRGGBB。");
        return [(rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255];
    }
}