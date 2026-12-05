using System.Numerics;
using XuanYu.Core.Geodesy;
using XuanYu.Editor.Camera;
using XuanYu.World;
using XuanYu.World.Ecs;

namespace XuanYu.Editor.Preview;

public sealed partial class EntityModalTransform
{
    private readonly Transform _original;
    private readonly Matrix4x4 _matrix;
    private readonly uint _width, _height;
    private readonly Vector2 _start, _center;
    private readonly Vector3 _viewAxis;
    private readonly EnuFrame? _frame;
    public GeoGizmoMode Mode { get; }

    private EntityModalTransform(Transform original, Matrix4x4 matrix, uint width, uint height,
        Vector2 start, Vector2 center, Vector3 viewAxis, GeoGizmoMode mode)
    {
        _original = original; _matrix = matrix; _width = width; _height = height;
        _start = start; _center = center; _viewAxis = viewAxis; Mode = mode;
        _frame = original.Spatial.Space == SpatialSpace.Ecef ? new(original.Spatial.ToGeo()) : null;
    }

    public static EntityModalTransform? Begin(Transform original, Matrix4x4 matrix,
        uint width, uint height, Vector2 start, GeoGizmoMode mode)
    {
        var layout = GeoGizmoLayout.Create(matrix, width, height);
        if (layout is null || mode == GeoGizmoMode.Select ||
            !ViewportScreenRay.TryCreate(matrix, start, width, height, out _, out _) ||
            !ViewportScreenRay.TryCreate(matrix, layout.Center, width, height, out _, out var axis)) return null;
        return new(original, matrix, width, height, start, layout.Center, axis, mode);
    }

    public bool TryEvaluate(Vector2 pixel, GeoGizmoHandle constraint, float? number,
        out Transform value)
    {
        value = _original;
        if (Mode == GeoGizmoMode.Translate)
        {
            Vector3 movement = default;
            if (number is null && !TryMovement(pixel, constraint, out movement)) return false;
            if (number is float distance)
            {
                var direction = Axis(constraint);
                if (direction == Vector3.Zero)
                {
                    _ = TryMovement(pixel, constraint, out movement);
                    direction = movement.LengthSquared() > 1e-12f ? Vector3.Normalize(movement) :
                        (constraint.HasFlag(GeoGizmoHandle.E) ? Vector3.UnitX : Vector3.UnitY);
                }
                movement = direction * distance;
            }
            var p = _original.Spatial;
            if (movement == Vector3.Zero) return true;
            if (!Finite(movement)) return false;
            var position = _frame is null ? SpatialPosition.FromLocal(p.X + movement.X, p.Y + movement.Y, p.Z + movement.Z) :
                SpatialPosition.FromEnu(_frame, new EnuPosition(movement.X, movement.Y, movement.Z));
            value = Transform.FromSpatial(position, _original.Rotation, _original.Scale);
        }
        else if (Mode == GeoGizmoMode.Rotate)
        {
            var axis = Axis(constraint);
            if (axis == Vector3.Zero) axis = _viewAxis;
            float radians = number is float degrees ? degrees * (MathF.PI / 180) : Rotation(pixel, axis);
            if (!float.IsFinite(radians)) return false;
            if (radians != 0) value = _original with { Rotation = Quaternion.Normalize(
                Quaternion.Concatenate(_original.Rotation, Quaternion.CreateFromAxisAngle(axis, radians))) };
        }
        else
        {
            float factor = number ?? ScaleFactor(pixel);
            if (!float.IsFinite(factor) || factor <= 0) return false;
            var scale = _original.Scale * new Vector3(constraint.HasFlag(GeoGizmoHandle.E) ? factor : 1,
                constraint.HasFlag(GeoGizmoHandle.N) ? factor : 1, constraint.HasFlag(GeoGizmoHandle.U) ? factor : 1);
            if (!Finite(scale) || scale.X <= 0 || scale.Y <= 0 || scale.Z <= 0) return false;
            value = _original with { Scale = scale };
        }
        return true;
    }

    private static bool Finite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
}