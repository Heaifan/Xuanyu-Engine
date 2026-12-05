using System.Numerics;
using XuanYu.Core.Geodesy;
using XuanYu.World;
using XuanYu.World.Ecs;

namespace XuanYu.Editor.Preview;

public sealed partial class PreviewScene
{
    public bool LinkOrganizationLayout { get; set; }

    private Dictionary<Guid, Transform> CaptureLayout(Guid root)
    {
        var origin = World.Find(root)!.Transform;
        var result = new Dictionary<Guid, Transform> { [root] = origin };
        if (!LinkOrganizationLayout) return result;
        var pending = new Stack<Guid>(World.GetOrganizationChildren(root));
        while (pending.TryPop(out Guid id))
        {
            var current = World.Find(id)!.Transform;
            if (current.Spatial.Space == origin.Spatial.Space) result.Add(id, current);
            foreach (Guid child in World.GetOrganizationChildren(id)) pending.Push(child);
        }
        return result;
    }

    private void ApplyLayout(Guid root, Dictionary<Guid, Transform> baseline, Transform next)
    {
        var origin = baseline[root];
        if (next == origin) { ApplyTransforms(baseline); return; }
        World.SetTransform(root, next);
        if (baseline.Count == 1) return;
        bool geographic = origin.Spatial.Space == SpatialSpace.Ecef;
        var oldFrame = geographic ? new EnuFrame(origin.Spatial.ToGeo()) : null;
        var newFrame = geographic ? new EnuFrame(next.Spatial.ToGeo()) : null;
        var layout = LayoutMatrix(origin, next);
        foreach (var (id, member) in baseline)
        {
            if (id == root) continue;
            var position = MoveMember(member.Spatial, origin.Spatial, next.Spatial,
                oldFrame, newFrame, layout);
            World.SetTransform(id, Transform.FromSpatial(position, member.Rotation, member.Scale));
        }
    }

    private static Matrix4x4 LayoutMatrix(Transform origin, Transform next)
    {
        if (origin.Rotation == next.Rotation && origin.Scale == next.Scale) return Matrix4x4.Identity;
        // 组织缩放仅改变布局间距；原轴为零时不存在可恢复的缩放比例。
        static float Ratio(float old, float value) => old == 0 ? 1 : value / old;
        var ratio = new Vector3(Ratio(origin.Scale.X, next.Scale.X),
            Ratio(origin.Scale.Y, next.Scale.Y), Ratio(origin.Scale.Z, next.Scale.Z));
        return Matrix4x4.CreateFromQuaternion(Quaternion.Inverse(origin.Rotation)) *
            Matrix4x4.CreateScale(ratio) * Matrix4x4.CreateFromQuaternion(next.Rotation);
    }

    private static SpatialPosition MoveMember(SpatialPosition member, SpatialPosition origin,
        SpatialPosition next, EnuFrame? oldFrame, EnuFrame? newFrame, Matrix4x4 matrix)
    {
        if (member == origin) return next;
        var offset = member.RelativeTo(origin);
        if (oldFrame is not null)
        {
            var enu = member.ToEnu(oldFrame);
            offset = (enu.East, enu.North, enu.Up);
        }
        var (x, y, z) = offset;
        double a = x * matrix.M11 + y * matrix.M21 + z * matrix.M31;
        double b = x * matrix.M12 + y * matrix.M22 + z * matrix.M32;
        double c = x * matrix.M13 + y * matrix.M23 + z * matrix.M33;
        return newFrame is null ? SpatialPosition.FromLocal(next.X + a, next.Y + b, next.Z + c)
            : SpatialPosition.FromEnu(newFrame, new EnuPosition(a, b, c));
    }

    private void ApplyTransforms(Dictionary<Guid, Transform> values)
    {
        foreach (var (id, value) in values) World.SetTransform(id, value);
    }
}