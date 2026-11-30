using Xunit;
using XuanYu.Core.Geodesy;
using XuanYu.World.Ecs;
using XuanYu.World.Zoc;

namespace XuanYu.World.Tests.Ecs;

public sealed class test_E604AScene
{
    [Fact]
    public void OrganizationUsesLivePositions_NotVisibilityOrAggregateMarkers()
    {
        var scene = new WorldScene();
        var root = scene.Create("Root", SpatialPosition.FromLocal(900, 900, 0)).Id;
        var group = scene.Create("Group").Id;
        var a = scene.Create("A", SpatialPosition.FromLocal(.5, .5, 0)).Id;
        var b = scene.Create("B", SpatialPosition.FromLocal(9.5, .5, 0)).Id;
        scene.SetOrganizationParent(group, root);
        scene.SetOrganizationParent(a, group);
        scene.SetOrganizationParent(b, root);
        var contributors = new HashSet<Guid> { a, b };
        var p = new ZocProfile(10, 1.5, 1);
        var first = ZocSceneReader.BuildLocal(scene, root, contributors, p);
        Assert.Equal(2, first.SourceCount);
        Assert.Equal(1, first.GraphComponents);
        scene.SetVisible(a, false);
        var hidden = ZocSceneReader.BuildLocal(scene, root, contributors, p);
        Assert.True(first.Mask.Cells.SetEquals(hidden.Mask.Cells));
        scene.SetSpatialPosition(b, SpatialPosition.FromLocal(30.5, .5, 0));
        Assert.Equal(2, ZocSceneReader.BuildLocal(scene, root, contributors, p).GraphComponents);
        scene.SetOrganizationParent(b, null);
        Assert.Equal(1, ZocSceneReader.BuildLocal(scene, root, contributors, p).SourceCount);
        scene.SetOrganizationParent(b, root);
        contributors.Remove(a);
        Assert.Equal(1, ZocSceneReader.BuildLocal(scene, root, contributors, p).SourceCount);
        scene.Delete(b);
        Assert.Empty(ZocSceneReader.BuildLocal(scene, root, contributors, p).Mask.Cells);
    }

    [Fact]
    public void ExplicitRootContributor_IsCountedAndEcefIsNotFlattened()
    {
        var scene = new WorldScene();
        var root = scene.Create("Local").Id;
        var geo = scene.Create("Global", SpatialPosition.FromGeo(new GeoCoordinate(23, 121, 0))).Id;
        scene.SetOrganizationParent(geo, root);
        var p = new ZocProfile(10, 1.5, 1);
        Assert.Equal(1, ZocSceneReader.BuildLocal(scene, root, new HashSet<Guid> { root }, p).SourceCount);
        Assert.Throws<InvalidOperationException>(() =>
            ZocSceneReader.BuildLocal(scene, root, new HashSet<Guid> { geo }, p));
    }
}