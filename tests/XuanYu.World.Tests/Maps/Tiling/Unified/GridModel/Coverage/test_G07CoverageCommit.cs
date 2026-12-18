using XuanYu.World.Maps;
using Xunit;

namespace XuanYu.World.Tests.Maps;

public sealed class test_G07CoverageCommit
{
    [Fact]
    public void ParentReplacement_IsAtomicBalancedAndUpdatesAllEdgeMasks()
    {
        var root = new GeoUnifiedTile(6, 529, 199);
        var initial = new GeoUnifiedCoverage(root);
        Assert.False(initial.TryRefine(root, _ => false, out var waiting));
        Assert.Same(initial, waiting);
        Assert.True(initial.TryRefine(root, _ => true, out var four));
        Assert.Equal(4, four.Leaves.Count);
        var sw = root.Child(0, 0);
        var ne = root.Child(1, 1);
        var eastNeighbor = root.Child(1, 0);
        var eastChild = sw.Child(1, 0);
        Assert.False(four.TryRefine(sw, tile => tile != eastNeighbor, out var neighborWaiting));
        Assert.Same(four, neighborWaiting);
        Assert.False(four.TryRefine(sw, tile => tile != eastChild, out var childWaiting));
        Assert.Same(four, childWaiting);
        Assert.Equal(0, four.EdgeMask(sw));
        Assert.True(four.TryRefine(sw, _ => true, out var seven));
        Assert.Equal(7, seven.Leaves.Count);
        Assert.Equal(8, seven.EdgeMask(eastChild));
        Assert.Equal(2, seven.EdgeMask(sw.Child(0, 1)));
        Assert.Equal(2 | 8, seven.EdgeMask(sw.Child(1, 1)));
        Assert.False(seven.TryRefine(eastChild, _ => true, out var rejected));
        Assert.Same(seven, rejected);
        Assert.True(seven.TryRefine(ne, _ => true, out var ten));
        Assert.Equal(1 | 4, ten.EdgeMask(ne.Child(0, 0)));
        Assert.True(ten.TryCoarsen(ne, _ => true, out var restored));
        Assert.Equal(2 | 8, restored.EdgeMask(sw.Child(1, 1)));
        Assert.True(restored.TryCoarsen(sw, _ => true, out var originalFour));
        Assert.Equal(four.Leaves.OrderBy(t => t.X).ThenBy(t => t.Y),
            originalFour.Leaves.OrderBy(t => t.X).ThenBy(t => t.Y));
    }

    [Fact]
    public void CandidateEdgeResources_MustBeReadyBeforeDirectOrSelectorCommit()
    {
        var root = new GeoUnifiedTile(6, 529, 199);
        var initial = new GeoUnifiedCoverage(root);
        Assert.True(initial.TryRefineWithEdges(root, (_, _) => true, out var four));
        var target = root.Child(0, 0);
        Assert.False(four.TryRefineWithEdges(target, (_, mask) => mask == 0, out var waiting));
        Assert.Same(four, waiting);
        Assert.True(four.TryRefineWithEdges(target, (_, _) => true, out var seven));
        Assert.Equal(8, seven.EdgeMask(target.Child(1, 0)));
        var selector = new GeoUnifiedSelector();
        var blocked = selector.StepWithEdges(four, tile => tile == target ? 10 : 2,
            (_, mask) => mask == 0);
        Assert.Same(four, blocked.Coverage);
        Assert.Equal(target, blocked.BlockedTile);
        var ready = selector.StepWithEdges(four, tile => tile == target ? 10 : 2,
            (_, _) => true);
        Assert.Equal(7, ready.Coverage.Leaves.Count);
    }
}