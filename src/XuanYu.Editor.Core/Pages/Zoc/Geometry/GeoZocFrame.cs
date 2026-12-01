using XuanYu.Core.Geodesy;
using XuanYu.World.Ecs;
using XuanYu.World.Zoc;

namespace XuanYu.Editor.Pages;

public sealed class GeoZocFrame
{
    public const double RegionalRadiusMeters = 500_000d;
    public GeoCoordinate? Origin { get; }
    public EnuFrame? Anchor { get; }
    public SpatialSpace Space => Anchor is null ? SpatialSpace.Local : SpatialSpace.Ecef;
    private readonly EcefPosition _up;
    private const double A2 = Wgs84.SemiMajorAxisMeters * Wgs84.SemiMajorAxisMeters;
    private const double B2 = Wgs84.SemiMinorAxisMeters * Wgs84.SemiMinorAxisMeters;

    public GeoZocFrame(GeoCoordinate? origin)
    {
        Origin = origin;
        Anchor = origin is { } geo ? new EnuFrame(geo) : null;
        if (Anchor is { } anchor)
        {
            var up = anchor.ToEcef(new EnuPosition(0, 0, 1));
            var o = anchor.OriginEcef;
            _up = new(up.X - o.X, up.Y - o.Y, up.Z - o.Z);
        }
    }

    public bool TryProject(SpatialPosition position, out ZocPoint point)
    {
        point = default;
        if (position.Space != Space) return false;
        if (Anchor is null) { point = new(position.X, position.Y); return true; }
        var geo = position.ToGeo();
        var sea = Wgs84.ToEcef(new GeoCoordinate(geo.LatitudeDegrees, geo.LongitudeDegrees, 0));
        if (Dot(sea, _up) <= 0) return false;
        var p = Anchor.ToEnu(sea);
        if (p.East * p.East + p.North * p.North > RegionalRadiusMeters * RegionalRadiusMeters)
            return false;
        point = new(p.East, p.North);
        return true;
    }

    // 沿参考帧 Up 与椭球求交，反解水平投影；不能直接把切平面 z=0 当成地表。
    public bool TryHorizontal(double x, double y, out GeoCoordinate horizontal)
    {
        horizontal = default;
        if (Anchor is null) return false;
        var p = Anchor.ToEcef(new EnuPosition(x, y, 0));
        double a = Dot(_up, _up), b = Dot(p, _up), c = Dot(p, p) - 1d;
        double d = b * b - a * c;
        if (d < 0 || b <= 0) return false;
        double t = -c / (b + Math.Sqrt(d));
        var geo = Wgs84.ToGeo(new EcefPosition(p.X + t * _up.X, p.Y + t * _up.Y, p.Z + t * _up.Z));
        horizontal = new(geo.LatitudeDegrees, geo.LongitudeDegrees, 0);
        return true;
    }

    private static double Dot(EcefPosition a, EcefPosition b) =>
        (a.X * b.X + a.Y * b.Y) / A2 + a.Z * b.Z / B2;
}