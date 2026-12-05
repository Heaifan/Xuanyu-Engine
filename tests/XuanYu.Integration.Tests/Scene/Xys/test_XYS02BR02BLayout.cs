using System.Numerics;
using XuanYu.Core.Geodesy;
using XuanYu.Editor.Preview;
using XuanYu.Editor.Preview.Persistence;
using XuanYu.World;
using XuanYu.World.Ecs;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYS02BR02BLayout
{
    [Fact]
    public void LocalLayoutIsOptInAndRecursiveWithSingleHistoryEntry()
    {
        var scene = new PreviewScene();
        Guid root = scene.CreateLogicEntity().Id;
        Guid a = scene.CreateLogicEntity(SpatialPosition.FromLocal(2, 0, 0)).Id;
        Guid b = scene.CreateLogicEntity(SpatialPosition.FromLocal(4, 0, 0)).Id;
        scene.SetOrganizationParent(a, root); scene.SetOrganizationParent(b, a);
        scene.SetTransform(root, Transform.Identity with { Position = Vector3.UnitX });
        Assert.Equal(new Vector3(2, 0, 0), scene.World.Find(a)!.Transform.Position);
        scene.UndoTransform();
        scene.LinkOrganizationLayout = true;
        var original = scene.World.Find(root)!.Transform;
        var next = original with { Position = new Vector3(10, 0, 0) };
        scene.BeginTransformEdit(root);
        scene.SetTransform(root, next with { Position = new Vector3(5, 0, 0) });
        scene.SetTransform(root, next);
        scene.EndTransformEdit(true);
        Assert.Equal(new Vector3(12, 0, 0), scene.World.Find(a)!.Transform.Position);
        Assert.Equal(new Vector3(14, 0, 0), scene.World.Find(b)!.Transform.Position);
        scene.UndoTransform();
        Assert.Equal(original, scene.World.Find(root)!.Transform);
        Assert.Equal(new Vector3(4, 0, 0), scene.World.Find(b)!.Transform.Position);
        Assert.True(scene.CanUndoTransform);
        scene.UndoTransform(); Assert.Null(scene.World.GetOrganizationParent(b));
        scene.UndoTransform(); Assert.Null(scene.World.GetOrganizationParent(a));
        Assert.False(scene.CanUndoTransform);
        scene.RedoTransform(); Assert.Equal(root, scene.World.GetOrganizationParent(a));
        scene.RedoTransform(); Assert.Equal(a, scene.World.GetOrganizationParent(b));
        scene.RedoTransform();
        scene.BeginTransformEdit(root);
        scene.SetTransform(root, original);
        scene.EndTransformEdit(false);
        Assert.Equal(next, scene.World.Find(root)!.Transform);
        Assert.Equal(new Vector3(12, 0, 0), scene.World.Find(a)!.Transform.Position);
    }

    [Fact]
    public void RotationAndScaleChangeSpacingWithoutChangingMemberAppearance()
    {
        var scene = new PreviewScene { LinkOrganizationLayout = true };
        Guid root = scene.CreateLogicEntity().Id;
        Guid child = scene.CreateLogicEntity(SpatialPosition.FromLocal(3, 0, 0)).Id;
        scene.SetOrganizationParent(child, root);
        var original = scene.World.Find(child)!.Transform;
        var rotated = Transform.Identity with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2) };
        scene.SetTransform(root, rotated);
        Assert.InRange(Vector3.Distance(new Vector3(0, 3, 0), scene.World.Find(child)!.Transform.Position), 0, 0.00001f);
        scene.SetTransform(root, rotated with { Scale = new Vector3(2) });
        var member = scene.World.Find(child)!.Transform;
        Assert.InRange(Vector3.Distance(new Vector3(0, 6, 0), member.Position), 0, 0.00001f);
        Assert.Equal(original.Rotation, member.Rotation); Assert.Equal(original.Scale, member.Scale);
        scene.SetTransform(child, member with { Position = Vector3.One });
        Assert.Equal(Vector3.Zero, scene.World.Find(root)!.Transform.Position);
        Assert.Equal(root, scene.World.GetOrganizationParent(child));
    }

    [Fact]
    public void GeographicLayoutUsesRootEnuAndLeavesOtherSpaceUnchanged()
    {
        using var project = new TestAssetProject();
        var scene = new PreviewScene(project.Root) { LinkOrganizationLayout = true };
        var frame = new EnuFrame(new GeoCoordinate(23.5, 121.1, 100));
        Guid root = scene.CreateLogicEntity(SpatialPosition.FromGeo(frame.Origin)).Id;
        Guid a = scene.CreateLogicEntity(SpatialPosition.FromEnu(frame, new(10, 20, 3))).Id;
        Guid local = scene.CreateLogicEntity().Id;
        scene.SetOrganizationParent(a, root); scene.SetOrganizationParent(local, root);
        var before = scene.World.Find(a)!.Transform;
        var target = new GeoCoordinate(23.6, 121.2, 150);
        var next = Transform.FromSpatial(SpatialPosition.FromGeo(target), Quaternion.Identity, Vector3.One);
        scene.SetTransform(root, next);
        var pos = scene.World.GetSpatialPosition(a).ToEnu(new EnuFrame(target));
        Assert.InRange(Math.Abs(pos.East - 10), 0, 0.0001);
        Assert.InRange(Math.Abs(pos.North - 20), 0, 0.0001);
        Assert.InRange(Math.Abs(pos.Up - 3), 0, 0.0001);
        Assert.Equal(Transform.Identity, scene.World.Find(local)!.Transform);
        scene.UndoTransform(); Assert.Equal(before, scene.World.Find(a)!.Transform);
        scene.RedoTransform();
        string path = Path.Combine(project.Root, "layout.xyscene");
        SceneFile.Save(scene, path);
        var loaded = new PreviewScene(project.Root);
        SceneFile.Load(loaded, path);
        Assert.Equal(scene.World.Find(a), loaded.World.Find(a));
        Assert.Equal(root, loaded.World.GetOrganizationParent(a));
        Assert.False(loaded.LinkOrganizationLayout);
    }
}