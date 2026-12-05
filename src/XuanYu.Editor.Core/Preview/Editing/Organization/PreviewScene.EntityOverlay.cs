using System.Numerics;
using XuanYu.Runtime;

namespace XuanYu.Editor.Preview;

public sealed record EntityOverlayNode(Guid Id, Guid? Parent, string? Name, Vector2 Center, float LabelY);

public sealed partial class PreviewScene
{
    public bool ShowEntityNames { get; set; }
    public bool ShowOrganizationLinks { get; set; }

    public IReadOnlyList<EntityOverlayNode> CaptureEntityOverlay(Matrix4x4 projection,
        uint width, uint height, GeoRenderFrame? geographic = null)
    {
        if (width == 0 || height == 0) return [];
        var result = new List<EntityOverlayNode>();
        foreach (var item in _objects)
        {
            if (!item.Visible || item.IsGeographic != (geographic is not null) || GetActiveMesh(item.Id) is null) continue;
            if (geographic is not null && !geographic.IsAboveHorizon(World.GetSpatialPosition(item.Id).ToEcef())) continue;
            bool billboard = WorldRenderBridge.IsBillboard(GetRepresentation(item.Id));
            var matrix = geographic is null ? LocalDrawMatrix(item.Id, projection, width, height)
                : GeographicDrawMatrix(item.Id, geographic, width, height);
            var clip = new Vector4(matrix.M41, matrix.M42, matrix.M43, matrix.M44);
            if (clip.W <= 0 || clip.Z < 0 || clip.Z > clip.W) continue;
            var center = GeoGizmoLayout.Screen(clip, width, height);
            if (!float.IsFinite(center.X) || !float.IsFinite(center.Y) ||
                center.X < 0 || center.X >= width || center.Y < 0 || center.Y >= height) continue;
            // Billboard 源网格以中心为原点，M22 对应归一化显示尺寸。
            float labelY = center.Y + (billboard ? MathF.Abs(matrix.M22 / clip.W) * height / 4 : 0);
            result.Add(new(item.Id, World.GetOrganizationParent(item.Id), billboard ? item.Name : null, center, labelY));
        }
        return result;
    }
}