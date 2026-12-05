using System.Numerics;
using XuanYu.Runtime;
using XuanYu.World;
using XuanYu.World.Ecs;

namespace XuanYu.Editor.Preview;

public static partial class PreviewMeshPicker
{
    internal static Guid? PickBillboard(PreviewScene scene, Vector2 pixel, uint width, uint height,
        Matrix4x4 projection, GeoRenderFrame? frame = null) =>
        PickBillboard(scene.World, scene.EntityRenderBridge, pixel, width, height, projection, frame);

    internal static Guid? PickBillboard(WorldScene world, WorldRenderBridge bridge, Vector2 pixel,
        uint width, uint height, Matrix4x4 projection, GeoRenderFrame? frame = null)
    {
        Guid? selected = null;
        float nearest = 1;
        foreach (var item in world.Entities)
        {
            var spatial = item.Transform.Spatial;
            if (!item.IsVisible || (spatial.Space == SpatialSpace.Ecef) != (frame is not null) ||
                !WorldRenderBridge.IsBillboard(bridge.GetRepresentation(item.Id)) ||
                bridge.GetActiveMesh(item.Id) is not { } mesh) continue;
            if (frame is not null && !frame.IsAboveHorizon(spatial.ToEcef())) continue;
            var matrix = frame is null ? bridge.LocalModelToClip(item.Id, projection, width, height)
                : bridge.GeographicModelToClip(item.Id, frame, width, height);
            if (!VisibleBillboard(matrix)) continue;
            float depth = matrix.M43/matrix.M44;
            if (depth > nearest || !Hits(mesh, pixel, matrix, width, height)) continue;
            nearest = depth;
            selected = item.Id;
        }
        return selected;
    }
}