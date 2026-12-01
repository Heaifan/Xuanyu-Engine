using System.Numerics;
using XuanYu.Core.Geodesy;
using XuanYu.Editor.Preview.Terrain;
using XuanYu.Render;
using XuanYu.Runtime;
using XuanYu.World.Maps;
using XuanYu.World.Zoc;

namespace XuanYu.Editor.Pages;

public sealed partial class Workbench
{
    private readonly ZocMeshCache _localZoc = new(), _geoZoc = new();

    private RenderDraw? LocalZocDraw(Matrix4x4 projection)
    {
        if (!Zoc.Enabled || !ZocPage) return null;
        var snapshot = ReadZoc();
        var terrain = _terrainPreview is { } p && ReferenceEquals(p.Scene, Scene) ? p : null;
        object? surface = terrain is null ? null : terrain.Scene.Objects
            .FirstOrDefault(o => o.Id == terrain.TerrainObjectId)?.Mesh;
        var mesh = _localZoc.Read(snapshot, (terrain, surface), Zoc.Style, ZocSelectedSlot,
            (x, y, pivot) => LocalPoint(terrain, x, y, pivot));
        var origin = _localZoc.Pivot;
        return mesh is null ? null : new RenderDraw(mesh,
            Matrix4x4.CreateTranslation((float)origin.X, (float)origin.Y, 0) * projection,
            true, false) { IsSurfaceOverlay = true };
    }

    private Vector3 LocalPoint(TerrainPreviewSession? terrain, double x, double y, ZocPoint pivot)
    {
        float z = Zoc.Style.WaterSurface ? 0 : terrain?.SampleSurface(new((float)x, (float)y)) ?? 0;
        return new((float)(x - pivot.X), (float)(y - pivot.Y), z + .025f);
    }

    private RenderDraw? GeographicZocDraw(GeoTerrainRenderSession source, GeoUnifiedLodSession cpu,
        GeoRenderFrame renderFrame)
    {
        if (!Zoc.Enabled || !ZocPage) return null;
        var snapshot = Zoc.Read(ZocWorld, source.G07Origin);
        var mesh = _geoZoc.Read(snapshot, cpu, Zoc.Style, ZocSelectedSlot,
            (x, y, pivot) => GeographicPoint(source, cpu, snapshot.Frame, x, y, pivot));
        if (mesh is null) return null;
        var pivot = _geoZoc.Pivot;
        var anchor = snapshot.Frame.Anchor!;
        if (!snapshot.Frame.TryHorizontal(pivot.X, pivot.Y, out var horizontal)) return null;
        if (!renderFrame.IsAboveHorizon(Wgs84.ToEcef(horizontal))) return null;
        var offset = renderFrame.ToRelative(anchor.ToEcef(new EnuPosition(pivot.X, pivot.Y, 0)));
        return new RenderDraw(mesh, Matrix4x4.CreateTranslation(offset) * renderFrame.RelativeProjection,
            true, false) { IsSurfaceOverlay = true };
    }

    private Vector3? GeographicPoint(GeoTerrainRenderSession source, GeoUnifiedLodSession cpu,
        GeoZocFrame frame, double x, double y, ZocPoint pivot)
    {
        if (!frame.TryHorizontal(x, y, out var horizontal)) return null;
        XuanYu.World.Ecs.SpatialPosition position;
        if (Zoc.Style.WaterSurface)
            position = source.ResolveG07Orthometric(new(horizontal.LatitudeDegrees, horizontal.LongitudeDegrees, .75));
        else if (source.ResolveG07Ground(cpu, horizontal, .75, out position).Status != GeoSampleStatus.Valid)
            return null;
        var point = frame.Anchor!.ToEnu(position.ToEcef());
        return new((float)(point.East - pivot.X), (float)(point.North - pivot.Y), (float)point.Up);
    }
}