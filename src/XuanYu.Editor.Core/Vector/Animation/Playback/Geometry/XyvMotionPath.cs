namespace XuanYu.Editor.Xyv;

internal sealed class XyvMotionPath
{
    private const int Steps = 256;
    private readonly double[] _x, _y;
    private readonly double[] _distance = new double[Steps + 1];
    private readonly double? _angle;
    private readonly bool _reverse;

    internal XyvMotionPath(string path, string rotate)
    {
        var (shape, values) = XyvPathMorph.Read(path);
        if (shape.Commands.Count != 2 || shape.Commands[1] is not ('L' or 'Q' or 'C'))
            throw new InvalidDataException("路径运动暂支持单段绝对 M+L/Q/C。");
        _x = values.Where((_, i) => i % 2 == 0).ToArray();
        _y = values.Where((_, i) => i % 2 != 0).ToArray();
        _angle = rotate is "auto" or "auto-reverse" ? null : XyvTrackValues.Number(rotate);
        _reverse = rotate == "auto-reverse";
        double x = _x[0], y = _y[0];
        for (int i = 1; i <= Steps; i++)
        {
            double t = i / (double)Steps;
            double nx = At(_x, t), ny = At(_y, t);
            double dx = nx - x, dy = ny - y;
            _distance[i] = _distance[i - 1] + Math.Sqrt(dx * dx + dy * dy);
            x = nx; y = ny;
        }
        if (!double.IsFinite(_distance[^1]) || _distance[^1] <= 0)
            throw new InvalidDataException("路径运动需要有限的非零路径长度。");
    }

    internal string Transform(double progress)
    {
        double length = Math.Clamp(progress, 0, 1) * _distance[^1];
        int i = Array.BinarySearch(_distance, length);
        double t;
        if (i >= 0) t = i / (double)Steps;
        else
        {
            i = ~i;
            t = (i - 1 + (length - _distance[i - 1]) / (_distance[i] - _distance[i - 1])) / Steps;
        }
        double x = At(_x, t), y = At(_y, t);
        double angle = _angle ?? Tangent(t) + (_reverse ? 180 : 0);
        return FormattableString.Invariant($"translate({x:G17} {y:G17}) rotate({angle:G17})");
    }

    private double Tangent(double t)
    {
        double a = Math.Max(0, t - 1e-5), b = Math.Min(1, t + 1e-5);
        return Math.Atan2(At(_y, b) - At(_y, a), At(_x, b) - At(_x, a)) * 180 / Math.PI;
    }

    private static double At(double[] v, double t)
    {
        double u = 1 - t;
        return v.Length switch
        {
            2 => u * v[0] + t * v[1],
            3 => u * u * v[0] + 2 * u * t * v[1] + t * t * v[2],
            _ => u * u * u * v[0] + 3 * u * u * t * v[1] + 3 * u * t * t * v[2] + t * t * t * v[3]
        };
    }
}