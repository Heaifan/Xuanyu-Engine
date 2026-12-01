using Xunit;
using XuanYu.Core.Geodesy;
using XuanYu.Editor.Pages;
using XuanYu.World;
using XuanYu.World.Ecs;

namespace XuanYu.Integration.Tests;

public sealed class test_E604BViewState
{
    [Fact]
    public void Selection_UsesRealLeavesAndIgnoresVisibility()
    {
        var world = new WorldScene();
        var root = world.Create("root").Id;
        var branch = world.Create("branch").Id;
        var leaf = world.Create("leaf", SpatialPosition.FromLocal(10, 20, 3)).Id;
        world.SetOrganizationParent(branch, root);
        world.SetOrganizationParent(leaf, branch);
        var state = new ZocViewState(); state.SetRoot(world, false, root);
        var first = state.Read(world, null);
        Assert.Equal(1, first.First.SourceCount);
        world.SetVisible(leaf, false);
        Assert.Same(first, state.Read(world, null));
        world.SetSpatialPosition(leaf, SpatialPosition.FromLocal(80, 20, 3));
        var moved = state.Read(world, null);
        Assert.NotSame(first, moved);
        Assert.False(first.First.Mask.Cells.SetEquals(moved.First.Mask.Cells));
        Assert.Equal(1, state.SelectedSlot(world, leaf));
        world.Delete(leaf);
        Assert.Empty(state.Read(world, null).First.Mask.Cells);
        world.Delete(branch);
        world.Delete(root);
        Assert.Empty(state.Read(world, null).First.Mask.Cells);
    }

    [Fact]
    public void OverlappingRoots_CancelComparisonWithoutChangingWorld()
    {
        var world = new WorldScene();
        var root = world.Create("root").Id;
        var leaf = world.Create("leaf").Id;
        world.SetOrganizationParent(leaf, root);
        var state = new ZocViewState();
        state.SetRoot(world, false, root); state.SetRoot(world, true, leaf);
        var result = state.Read(world, null);
        Assert.True(result.SharedParticipants);
        Assert.Empty(result.First.Mask.Cells);
        Assert.Equal(root, world.GetOrganizationParent(leaf));
    }

    [Fact]
    public void GeographicProjection_UsesStableFrameAndIgnoresHeight()
    {
        var anchor = new GeoCoordinate(23, 179.9999, 0);
        var frame = new GeoZocFrame(anchor);
        var a = SpatialPosition.FromGeo(new(23, -179.9999, 5));
        var b = SpatialPosition.FromGeo(new(23, -179.9999, 500));
        Assert.True(frame.TryProject(a, out var p));
        Assert.True(frame.TryProject(b, out var q));
        Assert.True(frame.TryHorizontal(p.X, p.Y, out var restored));
        Assert.InRange(Math.Abs(restored.LongitudeDegrees - a.ToGeo().LongitudeDegrees), 0, .000001);
        Assert.False(frame.TryProject(SpatialPosition.FromGeo(new(-23, -.0001, 0)), out _));
        Assert.InRange(p.X, 19, 22);
        Assert.InRange(Math.Abs(p.X - q.X), 0, .001);
        Assert.InRange(Math.Abs(p.Y - q.Y), 0, .001);
        var world = new WorldScene();
        var root = world.Create("global", a).Id;
        var state = new ZocViewState(); state.SetRoot(world, false, root);
        Assert.Equal(1, state.Read(world, null).ExcludedCount);
        var global = state.Read(world, anchor);
        Assert.Equal(1, global.First.SourceCount);
        Assert.Same(global, state.Read(world, anchor));
    }
}