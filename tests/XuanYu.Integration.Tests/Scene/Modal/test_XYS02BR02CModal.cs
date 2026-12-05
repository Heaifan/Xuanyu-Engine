using System.Numerics;
using XuanYu.Core.Geodesy;
using XuanYu.Editor.Preview;
using XuanYu.World;
using XuanYu.World.Ecs;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYS02BR02CModal
{
    private static EntityModalTransform Begin(GeoGizmoMode mode, Transform? original = null) =>
        EntityModalTransform.Begin(original ?? Transform.Identity, Matrix4x4.Identity,
            200, 200, new Vector2(150, 100), mode)!;

    [Fact]
    public void FreeMoveAxisAndNumericAreRelativeToOriginal()
    {
        var modal = Begin(GeoGizmoMode.Translate);
        Assert.True(modal.TryEvaluate(new(170, 130), GeoGizmoHandle.All, null, out var free));
        Assert.InRange(free.Position.X, .1999f, .2001f);
        Assert.InRange(free.Position.Y, .2999f, .3001f);
        Assert.True(modal.TryEvaluate(new(170, 130), GeoGizmoHandle.E, null, out var axis));
        Assert.Equal(0f, axis.Position.Y);
        Assert.True(modal.TryEvaluate(new(150, 100), GeoGizmoHandle.U, -5, out var exact));
        Assert.Equal(new Vector3(0, 0, -5), exact.Position);
        Assert.True(modal.TryEvaluate(new(150, 100), GeoGizmoHandle.All, null, out var reset));
        Assert.Equal(Transform.Identity, reset);
    }

    [Fact]
    public void RotationAndScaleUseOriginalAndRejectZeroScale()
    {
        var rotate = Begin(GeoGizmoMode.Rotate);
        Assert.True(rotate.TryEvaluate(new(100, 150), GeoGizmoHandle.All, null, out var r));
        var direction = Vector3.Transform(Vector3.UnitX, r.Rotation);
        Assert.InRange(direction.Y, .9999f, 1.0001f);
        var scale = Begin(GeoGizmoMode.Scale);
        Assert.True(scale.TryEvaluate(new(190, 100), GeoGizmoHandle.All, null, out var s));
        Assert.InRange(s.Scale.X, 1.7999f, 1.8001f);
        Assert.True(scale.TryEvaluate(new(150, 100), GeoGizmoHandle.EN, 2, out var plane));
        Assert.Equal(new Vector3(2, 2, 1), plane.Scale);
        Assert.False(scale.TryEvaluate(new(150, 100), GeoGizmoHandle.All, 0, out _));
    }

    [Fact]
    public void ModalEvaluationUsesExistingOrganizationTransaction()
    {
        var scene = new PreviewScene();
        var root = scene.CreateLogicEntity(); var child = scene.CreateLogicEntity();
        scene.World.SetTransform(child.Id, Transform.Identity with { Position = new Vector3(5, 0, 0) });
        scene.SetOrganizationParent(child.Id, root.Id);
        scene.LinkOrganizationLayout = true;
        var modal = Begin(GeoGizmoMode.Scale);
        scene.BeginTransformEdit(root.Id);
        Assert.True(modal.TryEvaluate(new(150, 100), GeoGizmoHandle.All, 2, out var next));
        scene.SetTransform(root.Id, next);
        scene.EndTransformEdit(true);
        Assert.Equal(new Vector3(10, 0, 0), scene.World.Find(child.Id)!.Transform.Position);
        scene.UndoTransform();
        Assert.Equal(new Vector3(5, 0, 0), scene.World.Find(child.Id)!.Transform.Position);
        scene.RedoTransform();
        Assert.Equal(new Vector3(10, 0, 0), scene.World.Find(child.Id)!.Transform.Position);
        scene.BeginTransformEdit(root.Id);
        scene.SetTransform(root.Id, Transform.Identity with { Scale = new Vector3(3) });
        scene.EndTransformEdit(false);
        Assert.Equal(new Vector3(10, 0, 0), scene.World.Find(child.Id)!.Transform.Position);
    }

    [Fact]
    public void GeographicNumericMoveUsesEnuMeters()
    {
        var origin = new GeoCoordinate(23.5, 121.1, 50);
        var original = Transform.FromSpatial(SpatialPosition.FromGeo(origin), Quaternion.Identity, Vector3.One);
        var modal = Begin(GeoGizmoMode.Translate, original);
        Assert.True(modal.TryEvaluate(new(150, 100), GeoGizmoHandle.E, 10, out var next));
        var enu = next.Spatial.ToEnu(new EnuFrame(origin));
        Assert.InRange(enu.East, 9.999, 10.001);
        Assert.InRange(enu.North, -.001, .001);
        Assert.InRange(enu.Up, -.001, .001);
    }
}