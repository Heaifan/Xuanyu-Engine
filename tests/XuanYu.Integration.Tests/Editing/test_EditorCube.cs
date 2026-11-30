using System.Numerics;
using Xunit;
using XuanYu.Editor.Preview;
using XuanYu.World;

namespace XuanYu.World.Tests;

public sealed class test_EditorCube
{
    [Fact]
    public void CreateEditRename_KeepIdentityWorldAndViewportInSync()
    {
        var scene = PreviewSeed.Create3D();
        PreviewObject original = Assert.Single(scene.Objects);
        PreviewObject created = scene.CreateCube();
        Assert.Equal("Cube_002", created.Name);
        Assert.NotEqual(original.Id, created.Id);
        Assert.Equal(2, scene.World.Entities.Count);
        Assert.Equal(2, scene.Objects.Count);
        Assert.Equal(created.Id, scene.SelectedId);
        Assert.Equal(36, created.Mesh!.VertexCount);
        Assert.Equal(2, scene.ViewportDraws(800, 600).Count);
        Assert.Equal(1.9f, scene.World.Find(created.Id)!.Transform.Position.X);
        var before = scene.ViewportDraws(800, 600)[1];
        var next = new Transform(new Vector3(2.5f, 0f, 1f),
            Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0.4f), new Vector3(1.2f, 0.8f, 1.5f));
        scene.SetTransform(created.Id, next);
        Assert.Equal(next, scene.World.Find(created.Id)!.Transform);
        Assert.NotEqual(before.ModelToClip, scene.ViewportDraws(800, 600)[1].ModelToClip);
        Assert.Equal(created.Id, scene.SelectedId);
        int notifications = 0;
        scene.EntityRenamed += () => notifications++;
        scene.Rename(created.Id, " Cube_Main ");
        Assert.Equal(created.Id, scene.SelectedId);
        Assert.Equal("Cube_Main", created.Name);
        Assert.Equal("Cube_Main", scene.World.Find(created.Id)!.Name);
        Assert.Equal(1, notifications);
        Assert.Equal(2, scene.ViewportDraws(800, 600).Count);
    }

    [Fact]
    public void DeleteAndCreate_ClearSelectionWithoutReusingIdentity()
    {
        var scene = PreviewSeed.Create3D();
        var removed = scene.CreateCube();
        Assert.True(scene.Delete(removed.Id));
        Assert.Null(scene.SelectedId);
        Assert.Null(scene.World.Find(removed.Id));
        Assert.Single(scene.Objects);
        Assert.Single(scene.ViewportDraws(800, 600));
        var created = scene.CreateCube();
        Assert.Equal("Cube_002", created.Name);
        Assert.NotEqual(removed.Id, created.Id);
        Assert.Equal(2, scene.World.Entities.Count);
    }

    [Fact]
    public void Rename_ShouldRejectBlankAndDuplicateNames()
    {
        var scene = PreviewSeed.Create3D();
        var cube = scene.CreateCube();
        Assert.Throws<ArgumentException>(() => scene.Rename(cube.Id, " "));
        Assert.Throws<InvalidOperationException>(() => scene.Rename(cube.Id, "Cube_001"));
        Assert.Equal("Cube_002", scene.World.Find(cube.Id)!.Name);
    }
}