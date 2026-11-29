using System.Numerics;
using System.Xml.Linq;

namespace XuanYu.Render;

internal sealed partial class SvgGradient
{
    private readonly (float Offset, Vector4 Color)[] _stops;
    private readonly Matrix3x2 _inverse;
    private readonly Vector2 _a, _b;
    private readonly float _radius;
    private readonly bool _radial;

    public SvgGradient(XElement node, SvgContour[] contours, SvgViewBox box)
    {
        _radial = node.Name.LocalName == "radialGradient";
        if (!_radial && node.Name.LocalName != "linearGradient")
            throw new InvalidDataException($"暂不支持 SVG 绘制资源：{node.Name.LocalName}。");
        Check(node, _radial ? "id gradientUnits gradientTransform spreadMethod cx cy r fx fy" : "id gradientUnits gradientTransform spreadMethod x1 y1 x2 y2");
        if ((string?)node.Attribute("spreadMethod") is { } spread && spread != "pad")
            throw new InvalidDataException("暂不支持重复或镜像渐变。");
        string units = (string?)node.Attribute("gradientUnits") ?? "objectBoundingBox";
        bool user = units == "userSpaceOnUse";
        if (!user && units != "objectBoundingBox") throw new InvalidDataException("无效 gradientUnits。");
        var points = contours.SelectMany(c => c.Points).ToArray();
        float x = points.Min(p => p.X), y = points.Min(p => p.Y);
        float w = points.Max(p => p.X) - x, h = points.Max(p => p.Y) - y;
        var mapping = user ? Matrix3x2.Identity : Matrix3x2.CreateScale(w, h) * Matrix3x2.CreateTranslation(x, y);
        if (!Matrix3x2.Invert(SvgTransform.Read((string?)node.Attribute("gradientTransform")) * mapping, out _inverse))
            throw new InvalidDataException("渐变坐标不可逆。");
        float N(string key, string fallback, float basis, float origin = 0) =>
            Coordinate((string?)node.Attribute(key) ?? fallback, user ? basis : 1, user ? origin : 0);
        if (_radial)
        {
            _a = new(N("cx", "50%", box.Width, box.X), N("cy", "50%", box.Height, box.Y));
            _b = new(N("fx", (string?)node.Attribute("cx") ?? "50%", box.Width, box.X),
                N("fy", (string?)node.Attribute("cy") ?? "50%", box.Height, box.Y));
            _radius = N("r", "50%", MathF.Sqrt((box.Width * box.Width + box.Height * box.Height) / 2));
            if (_radius <= 0 || Vector2.Distance(_a, _b) >= _radius) throw new InvalidDataException("暂不支持焦点位于圆外或零半径的径向渐变。");
        }
        else
        {
            _a = new(N("x1", "0%", box.Width, box.X), N("y1", "0%", box.Height, box.Y));
            _b = new(N("x2", "100%", box.Width, box.X), N("y2", "0%", box.Height, box.Y));
        }
        _stops = Stops(node);
    }

    public float Position(Vector2 p)
    {
        p = Vector2.Transform(p, _inverse);
        if (!_radial)
        {
            var delta = _b - _a;
            return delta.LengthSquared() == 0 ? 1 : Math.Clamp(Vector2.Dot(p - _a, delta) / delta.LengthSquared(), 0, 1);
        }
        var ray = p - _b; var focus = _b - _a;
        float a = ray.LengthSquared(), b = Vector2.Dot(ray, focus);
        if (a == 0) return 0;
        float hit = (-b + MathF.Sqrt(Math.Max(0, b*b - a*(focus.LengthSquared() - _radius*_radius)))) / a;
        return Math.Clamp(1 / hit, 0, 1);
    }

    public Vector4 Sample(Vector2 p)
    {
        float t = Position(p);
        if (t < _stops[0].Offset) return _stops[0].Color;
        for (int i = 1; i < _stops.Length; i++)
            if (t < _stops[i].Offset)
            {
                var a = _stops[i-1]; var b = _stops[i];
                return Vector4.Lerp(a.Color, b.Color, (t-a.Offset)/(b.Offset-a.Offset));
            }
        return _stops[^1].Color;
    }

}