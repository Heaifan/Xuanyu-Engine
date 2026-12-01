using System.Numerics;
using XuanYu.World.Zoc;

namespace XuanYu.Editor.Pages;

internal static class ZocContourInterpolation
{
    public const int Divisions = 4;
    public const int Side = Divisions + 1;

    public static void SamplePatch(ZocCellOutline contour, ZocCell cell,
        Span<ZocContourVertex> samples)
    {
        long x = cell.X, y = cell.Y;
        for (int i = 0; i < Side; i++)
        {
            float u = (float)i / Divisions;
            var a = Row(contour, x, y - 1, u);
            var b = Row(contour, x, y, u);
            var c = Row(contour, x, y + 1, u);
            var d = Row(contour, x, y + 2, u);
            for (int j = 0; j < Side; j++)
            {
                float v = (float)j / Divisions;
                samples[j * Side + i] = new(x + .5 + u, y + .5 + v, Curve(a, b, c, d, v));
            }
        }
    }

    private static Vector4 Row(ZocCellOutline contour, long x, long y, float t) =>
        Curve(contour.At(x - 1, y).Scores, contour.At(x, y).Scores,
            contour.At(x + 1, y).Scores, contour.At(x + 2, y).Scores, t);

    private static Vector4 Curve(Vector4 a, Vector4 b, Vector4 c, Vector4 d, float t)
    {
        if (t == 0f) return b;
        if (t == 1f) return c;
        var delta = c - b;
        var m = Slope(b - a, delta);
        var n = Slope(delta, d - c);
        float t2 = t * t, t3 = t2 * t;
        var value = (2 * t3 - 3 * t2 + 1) * b + (t3 - 2 * t2 + t) * m +
            (-2 * t3 + 3 * t2) * c + (t3 - t2) * n;
        // 限制过冲：纯标签边不会因细分突然产生其他区域。
        return Vector4.Clamp(value, Vector4.Min(b, c), Vector4.Max(b, c));
    }

    private static Vector4 Slope(Vector4 a, Vector4 b) => new(
        Slope(a.X, b.X), Slope(a.Y, b.Y), Slope(a.Z, b.Z), Slope(a.W, b.W));

    private static float Slope(float a, float b) => a > 0f && b > 0f ? MathF.Min(a, b) :
        a < 0f && b < 0f ? MathF.Max(a, b) : 0f;
}