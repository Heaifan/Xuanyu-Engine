using System.Numerics;
using XuanYu.Core.Geodesy;
using XuanYu.World.Ecs;
using XuanYu.World.Maps;
using XuanYu.World.Xys;

namespace XuanYu.Editor.Pages;

public sealed partial class Workbench
{
    public XysInstantiation DeployLocalXys(XysPackage package, string templateId)
    {
        if (IsSimulating || IsGeoTerrainPreview)
            throw new InvalidOperationException("当前不是本地实体编辑态。");
        var camera = Scene.Camera;
        var (x, y, _) = camera?.TargetMeters ?? (0d, 0d, 0d);
        float? ground = _terrainPreview is { } terrain && ReferenceEquals(terrain.Scene, Scene)
            ? terrain.SampleSurface(new Vector2((float)x, (float)y)) : null;
        double height = ground ?? 0f;
        var result = Scene.DeployXys(package, templateId, SpatialPosition.FromLocal(x, y, height));
        camera?.Focus(x, y, height);
        LogXysDeployment(result);
        return result;
    }

    public GeoElevationSample DeployG07Xys(GeoUnifiedLodSession cpu, GeoCoordinate horizontal,
        XysPackage package, string templateId, out XysInstantiation? result)
    {
        if (IsSimulating) throw new InvalidOperationException("运行态不允许部署编辑实体。");
        var source = G07PreviewSource ?? throw new InvalidOperationException("尚未导入地理地形。");
        var sample = source.ResolveG07Ground(cpu, horizontal, 0d, out var position);
        result = null;
        if (sample.Status != GeoSampleStatus.Valid) return sample;
        result = Scene.DeployXys(package, templateId, position);
        source.Camera.FrameTop(position.ToGeo(), Math.Max(100d, source.Camera.DistanceMeters));
        LogXysDeployment(result);
        return sample;
    }

    private void LogXysDeployment(XysInstantiation result)
    {
        var root = result.Instances[0];
        Log.Write($"[XYS/世界部署] {World.Find(root.Guid)!.Name} | 根ID={root.Guid:D} | 实体={result.Instances.Count}");
    }
}