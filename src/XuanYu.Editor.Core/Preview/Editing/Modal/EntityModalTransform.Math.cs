using System.Numerics;
using XuanYu.Editor.Camera;

namespace XuanYu.Editor.Preview;

public sealed partial class EntityModalTransform
{
    private static Vector3 Axis(GeoGizmoHandle handle) => handle switch
    {
        GeoGizmoHandle.E => Vector3.UnitX, GeoGizmoHandle.N => Vector3.UnitY,
        GeoGizmoHandle.U => Vector3.UnitZ, _ => Vector3.Zero
    };

    private bool TryMovement(Vector2 pixel, GeoGizmoHandle constraint, out Vector3 movement)
    {
        movement = default;
        if (constraint != GeoGizmoHandle.All)
        {
            var drag = GeoGizmoDrag.Begin(_matrix, _width, _height, constraint, _start);
            if (drag is null || !drag.TryDelta(pixel, out var delta)) return false;
            movement = new((float)delta.East, (float)delta.North, (float)delta.Up);
            return true;
        }
        if (!Hit(_start, _viewAxis, out var start) || !Hit(pixel, _viewAxis, out var end)) return false;
        movement = end - start;
        return true;
    }

    private bool Hit(Vector2 pixel, Vector3 normal, out Vector3 hit)
    {
        hit = default;
        if (!ViewportScreenRay.TryCreate(_matrix, pixel, _width, _height, out var origin, out var direction)) return false;
        float dot = Vector3.Dot(direction, normal);
        if (MathF.Abs(dot) < .05f) return false;
        float t = -Vector3.Dot(origin, normal) / dot;
        if (!float.IsFinite(t) || t < 0) return false;
        hit = origin + direction * t;
        return Finite(hit);
    }

    private float Rotation(Vector2 pixel, Vector3 axis)
    {
        if (Hit(_start, axis, out var a) && Hit(pixel, axis, out var b) &&
            a.LengthSquared() > 1e-10f && b.LengthSquared() > 1e-10f)
        {
            a = Vector3.Normalize(a); b = Vector3.Normalize(b);
            return MathF.Atan2(Vector3.Dot(axis, Vector3.Cross(a, b)), Vector3.Dot(a, b));
        }
        // 轴接近侧视或鼠标位于枢轴时，使用屏幕水平位移。
        return (pixel.X - _start.X) * (MathF.PI / 180);
    }

    private float ScaleFactor(Vector2 pixel)
    {
        float start = Vector2.Distance(_start, _center);
        float factor = start >= 8 ? Vector2.Distance(pixel, _center) / start :
            MathF.Exp((pixel.X - _start.X - pixel.Y + _start.Y) / 100);
        return Math.Clamp(factor, .01f, 100f);
    }
}