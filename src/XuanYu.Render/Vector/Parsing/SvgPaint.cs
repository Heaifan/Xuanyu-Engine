using System.Globalization;
using System.Numerics;
using System.Xml.Linq;

namespace XuanYu.Render;

internal readonly record struct SvgPaint(string Fill, string Stroke, float StrokeWidth,
    bool EvenOdd, float FillOpacity, float StrokeOpacity, float Opacity,
    string LineCap, string LineJoin, float MiterLimit)
{
    public static SvgPaint Default => new("black", "none", 1, false, 1, 1, 1, "butt", "miter", 4);
    private const string PaintNames = "fill stroke stroke-width fill-rule fill-opacity stroke-opacity opacity stroke-linecap stroke-linejoin stroke-miterlimit";
    private const string StyleNames = "id transform style data-xyv-id data-xyv-pivot data-xyv-anchor-modes data-xyv-locked display role aria-label aria-hidden vector-effect clip-rule clip-path " + PaintNames;

    public SvgPaint Apply(XElement e)
    {
        var style = ReadStyle((string?)e.Attribute("style"));
        string? Get(string name) => style.TryGetValue(name, out var value) ? value : (string?)e.Attribute(name);
        float Alpha(string name, float fallback) => Get(name) is { } value
            ? Math.Clamp(SvgNumbers.Value(value), 0, 1) : fallback;
        return new(Get("fill") ?? Fill, Get("stroke") ?? Stroke,
            Get("stroke-width") is { } w ? SvgNumbers.NonNegative(w) : StrokeWidth,
            Get("fill-rule") is { } r ? r switch
            { "evenodd" => true, "nonzero" => false, _ => throw new InvalidDataException("无效 fill-rule。") } : EvenOdd,
            Alpha("fill-opacity", FillOpacity), Alpha("stroke-opacity", StrokeOpacity), Alpha("opacity", 1),
            Get("stroke-linecap") is { } cap ? cap switch { "butt" or "round" or "square"=>cap, _=>throw new InvalidDataException("无效 stroke-linecap。") }:LineCap,
            Get("stroke-linejoin") is { } join ? join switch { "miter" or "round" or "bevel"=>join, _=>throw new InvalidDataException("无效 stroke-linejoin。") }:LineJoin,
            Get("stroke-miterlimit") is { } limit ? Math.Max(1,SvgNumbers.NonNegative(limit)):MiterLimit);
    }

    private static Dictionary<string, string> ReadStyle(string? value)
    {
        Dictionary<string, string> result = new(StringComparer.Ordinal);
        foreach (var item in (value ?? "").Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = item.Split(':', 2, StringSplitOptions.TrimEntries);
            if (pair.Length != 2 || !PaintNames.Split(' ').Contains(pair[0]) || pair[1].Length == 0)
                throw new InvalidDataException($"暂不支持 SVG style：{item}。");
            result[pair[0]] = pair[1];
        }
        return result;
    }

    public static void CheckAttributes(XElement e, string geometry)
    {
        if (e.Name.LocalName == "svg") geometry += " data-xya-symbol";
        if (e.Name.LocalName == "use") geometry += " data-xya-ref data-xya-node-offsets data-xya-stroke-space data-xya-clock data-xya-clip";
        if (e.Name.LocalName == "path") geometry += " data-xya-path-key";
        var allowed = (StyleNames + " " + geometry).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var a in e.Attributes())
            if (!a.IsNamespaceDeclaration && (a.Name.Namespace != XNamespace.None || !allowed.Contains(a.Name.LocalName)))
                throw new InvalidDataException($"暂不支持 SVG 属性：{e.Name.LocalName}/{a.Name}。");
    }

    public static Vector3? Color(string text)
    {
        text = text.Trim().ToLowerInvariant();
        if (text == "none") return null;
        if (text.Length == 4 && text[0] == '#')
            text = "#" + string.Concat(text[1..].Select(c => new string(c, 2)));
        if (text.Length == 7 && text[0] == '#' && int.TryParse(text.AsSpan(1),
            NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int rgb))
            return new Vector3((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255) / 255f;
        return text switch
        {
            "black" => Vector3.Zero, "white" => Vector3.One, "red" => Vector3.UnitX,
            "blue" => Vector3.UnitZ, "green" => new Vector3(0, 128/255f, 0),
            "yellow" => new Vector3(1,1,0), "gray" or "grey" => new Vector3(128/255f),
            _ => throw new InvalidDataException($"暂不支持 SVG 颜色：{text}。")
        };
    }
}