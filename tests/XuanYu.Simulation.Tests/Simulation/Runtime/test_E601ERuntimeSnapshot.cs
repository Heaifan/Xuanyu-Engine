using Xunit;
using XuanYu.Runtime;
using XuanYu.World;
using XuanYu.World.Ecs;

namespace XuanYu.World.Tests;

public sealed class test_E601ERuntimeSnapshot
{
    private readonly record struct Custom(int Value);
    private readonly record struct RuntimeOnly(int Value);

    [Fact]
    public void Play_CopiesStateAndIsolatesBothDirections()
    {
        var editor = new WorldScene();
        var p = SpatialPosition.FromLocal(1_000_000.01, 2, 3);
        var entity = editor.Create("A", p);
        var b = editor.Create("B").Id; var c = editor.Create("C").Id;
        editor.SetOrganizationParent(b, entity.Id);
        editor.AddComponent(entity.Id, new Custom(10));
        var session = new SimulationSession(editor);
        session.Start();
        var runtime = Assert.IsType<WorldScene>(session.RunningWorld);
        Assert.NotSame(editor, runtime);
        Assert.Equal(entity, runtime.Find(entity.Id));
        Assert.Equal(p, runtime.GetSpatialPosition(entity.Id));
        Assert.Equal(entity.Id, runtime.GetOrganizationParent(b));
        Assert.Equal(new Custom(10), runtime.GetComponent<Custom>(entity.Id));
        runtime.SetComponent(entity.Id, new Custom(99));
        Assert.Equal(new Custom(10), editor.GetComponent<Custom>(entity.Id));
        editor.SetComponent(entity.Id, new Custom(20));
        Assert.Equal(new Custom(99), runtime.GetComponent<Custom>(entity.Id));
        runtime.AddComponent(entity.Id, new RuntimeOnly(8));
        Assert.False(editor.HasComponent<RuntimeOnly>(entity.Id));
        runtime.RemoveComponent<Custom>(entity.Id);
        Assert.True(editor.HasComponent<Custom>(entity.Id));
        var moved = SpatialPosition.FromLocal(1_000_000.02, 2, 3);
        runtime.SetSpatialPosition(entity.Id, moved);
        runtime.SetOrganizationParent(b, c);
        session.Step();
        Assert.Equal(moved, runtime.GetSpatialPosition(entity.Id));
        Assert.Equal(p, editor.GetSpatialPosition(entity.Id));
        Assert.Equal(entity.Transform, editor.Find(entity.Id)!.Transform);
        Assert.Equal(c, runtime.GetOrganizationParent(b));
        Assert.Equal(entity.Id, editor.GetOrganizationParent(b));
        editor.SetVisible(entity.Id, false);
        Assert.True(runtime.Find(entity.Id)!.IsVisible);
        session.Stop(); Assert.Null(session.RunningWorld);
        session.Start();
        var next = Assert.IsType<WorldScene>(session.RunningWorld);
        Assert.Equal(p, next.GetSpatialPosition(entity.Id));
        Assert.Equal(entity.Id, next.GetOrganizationParent(b));
        Assert.False(next.Find(entity.Id)!.IsVisible);
        Assert.Equal(new Custom(20), next.GetComponent<Custom>(entity.Id));
        Assert.False(next.HasComponent<RuntimeOnly>(entity.Id));
        session.Stop();
    }

    [Fact]
    public void StopAndRestart_DiscardsRuntimeStructureAndResetsFixedTicks()
    {
        var editor = new WorldScene();
        var a = editor.Create("A"); var b = editor.Create("B");
        editor.AddComponent(a.Id, new Custom(10));
        var session = new SimulationSession(editor);
        Assert.Throws<InvalidOperationException>(() => session.Step());
        session.Start();
        var runtime = Assert.IsType<WorldScene>(session.RunningWorld);
        runtime.SetComponent(a.Id, new Custom(99));
        runtime.SetTransform(a.Id, Transform.Identity with { Position = new(5, 0, 0) });
        Assert.Equal(Transform.Identity, editor.Find(a.Id)!.Transform);
        Assert.True(runtime.Delete(b.Id));
        var c = runtime.Create("Runtime only");
        for (int i = 0; i < 30; i++) session.Step();
        Assert.Equal(30L, session.TickCount); Assert.Equal(1d, session.ElapsedSeconds);
        Assert.Throws<InvalidOperationException>(() => session.Start());
        session.Stop(); Assert.Null(session.RunningWorld);
        Assert.NotNull(editor.Find(b.Id)); Assert.Null(editor.Find(c.Id));
        Assert.Equal(Transform.Identity, editor.Find(a.Id)!.Transform);
        editor.SetComponent(a.Id, new Custom(42)); editor.Rename(a.Id, "Updated");
        session.Start();
        var next = Assert.IsType<WorldScene>(session.RunningWorld);
        Assert.NotSame(runtime, next);
        Assert.Equal(0L, session.TickCount); Assert.Equal(0d, session.ElapsedSeconds);
        Assert.Equal(new Custom(42), next.GetComponent<Custom>(a.Id));
        Assert.Equal("Updated", next.Find(a.Id)!.Name);
        Assert.NotNull(next.Find(b.Id)); Assert.Null(next.Find(c.Id));
        session.Stop();
    }
}