using System.Numerics;
using XuanYu.Runtime;
using XuanYu.World;
using XuanYu.World.Ecs;

namespace XuanYu.Editor.Preview;

public sealed record EntityOverlayNode(Guid Id, Guid? Parent, string? Name, Vector2 Center, float LabelY);

public sealed partial class PreviewScene
{
    internal WorldRenderBridge EntityRenderBridge => _bridge;
    public bool ShowEntityNames { get; set; }
    public bool ShowOrganizationLinks { get; set; }

    public IReadOnlyList<EntityOverlayNode> CaptureEntityOverlay(Matrix4x4 projection,
        uint width, uint height, GeoRenderFrame? geographic = null) =>
        CaptureEntityOverlay(World, _bridge, projection, width, height, geographic);

    internal static IReadOnlyList<EntityOverlayNode> CaptureEntityOverlay(WorldScene world,
        WorldRenderBridge bridge, Matrix4x4 projection, uint width, uint height, GeoRenderFrame? geographic)
    {
        if (width == 0 || height == 0) return [];
        var result = new List<EntityOverlayNode>();
        foreach (var item in world.Entities)
        {
            var spatial = item.Transform.Spatial;
            if (!item.IsVisible || (spatial.Space == SpatialSpace.Ecef) != (geographic is not null) ||
                bridge.GetActiveMesh(item.Id) is null) continue;
            if (geographic is not null && !geographic.IsAboveHorizon(spatial.ToEcef())) continue;
            bool billboard = WorldRenderBridge.IsBillboard(bridge.GetRepresentation(item.Id));
            var matrix = geographic is null ? bridge.LocalModelToClip(item.Id, projection, width, height)
                : bridge.GeographicModelToClip(item.Id, geographic, width, height);
            var clip = new Vector4(matrix.M41, matrix.M42, matrix.M43, matrix.M44);
            if (clip.W <= 0 || clip.Z < 0 || clip.Z > clip.W) continue;
            var center = GeoGizmoLayout.Screen(clip, width, height);
            if (!float.IsFinite(center.X) || !float.IsFinite(center.Y) ||
                center.X < 0 || center.X >= width || center.Y < 0 || center.Y >= height) continue;
            // Billboard 源网格以中心为原点，M22 对应归一化显示尺寸。
            float labelY = center.Y + (billboard ? MathF.Abs(matrix.M22 / clip.W) * height / 4 : 0);
            result.Add(new(item.Id, world.GetOrganizationParent(item.Id), billboard ? item.Name : null, center, labelY));
        }
        return result;
    }
}