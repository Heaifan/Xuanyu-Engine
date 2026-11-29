using System.Numerics;
using System.Xml.Linq;

namespace XuanYu.Render;

internal sealed partial class SvgGradient
{
    private static float Coordinate(string value, float basis, float origin) => value.EndsWith('%')
        ? origin + SvgNumbers.Value(value[..^1]) * basis / 100 : SvgNumbers.Value(value);

    private static void Check(XElement node, string attributes)
    {
        foreach (var a in node.Attributes())
            if (!a.IsNamespaceDeclaration && (a.Name.Namespace != XNamespace.None || !attributes.Split(' ').Contains(a.Name.LocalName)))
                throw new InvalidDataException($"暂不支持渐变属性：{a.Name}。");
    }

    private static (float, Vector4)[] Stops(XElement node)
    {
        List<(float, Vector4)> stops = []; float last = 0;
        foreach (var stop in node.Elements())
        {
            if (stop.Name != node.Name.Namespace + "stop") throw new InvalidDataException("渐变仅支持 stop 色标。");
            Check(stop, "offset stop-color stop-opacity id");
            last = Math.Max(last, Math.Clamp(Coordinate((string?)stop.Attribute("offset") ?? "0", 1, 0), 0, 1));
            var rgb = SvgPaint.Color((string?)stop.Attribute("stop-color") ?? "black") ?? throw new InvalidDataException("无效色标颜色。");
            float alpha = Math.Clamp(SvgNumbers.Value((string?)stop.Attribute("stop-opacity") ?? "1"), 0, 1);
            stops.Add((last, new Vector4(rgb, alpha)));
        }
        if (stops.Count == 0) throw new InvalidDataException("渐变缺少色标。");
        return stops.ToArray();
    }
}