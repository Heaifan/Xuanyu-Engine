using System.Numerics;
using XuanYu.Render;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYABillboardBatch
{
    private static RenderMesh Mesh(string id) => new(id, new float[]
        { 0,0,0,1,1,1,1, 1,0,0,1,1,1,1, 0,1,0,1,1,1,1 });
    private static RenderDraw Draw(RenderMesh mesh, float depth) =>
        new(mesh, Matrix4x4.CreateTranslation(0, 0, depth), true, false) { IsBillboard = true };

    [Fact]
    public void TenThousandIdenticalMeshesFormOneBatch()
    {
        var mesh = Mesh("same");
        var draws = Enumerable.Range(0, 10000).Select(i => Draw(mesh, i / 10000f)).ToArray();
        var sorted = BillboardBatchPlanner.Sort(draws);
        Assert.Equal(new BillboardBatch(0, 10000, true), Assert.Single(BillboardBatchPlanner.Plan(sorted, true)));
        Assert.Equal(10000, BillboardBatchPlanner.Plan(sorted, false).Count());
    }

    [Fact]
    public void AlternatingMeshesPreserveDepthOrder()
    {
        var a = Mesh("a"); var b = Mesh("b");
        var sorted = BillboardBatchPlanner.Sort([Draw(a,.1f),Draw(a,.9f),Draw(b,.5f)]);
        Assert.Equal(new[] { a,b,a }, sorted.Select(d => d.Mesh).ToArray());
        Assert.Equal(3, BillboardBatchPlanner.Plan(sorted,true).Count());
    }

    [Fact]
    public void CompatibleRunsKeepTheirOriginalOffsets()
    {
        var a = Mesh("a"); var b = Mesh("b");
        var sorted = BillboardBatchPlanner.Sort([Draw(a,.9f),Draw(a,.8f),Draw(b,.7f),Draw(b,.6f),Draw(a,.5f)]);
        Assert.Equal(new BillboardBatch[] { new(0,2,true),new(2,2,true),new(4,1,false) },
            BillboardBatchPlanner.Plan(sorted,true).ToArray());
    }

    [Fact]
    public void SpecialContourStateAndOverlaysStayOutOfInstanceRuns()
    {
        var a = Mesh("a");
        var sorted = BillboardBatchPlanner.Sort([Draw(a,.8f),Draw(a,.7f) with { ContourOpacity = .5f },
            Draw(a,.6f),Draw(a,.5f) with { IsSurfaceOverlay = true },Draw(a,.4f) with { Visible = false }]);
        Assert.Equal(3, sorted.Length);
        Assert.All(BillboardBatchPlanner.Plan(sorted,true), b => Assert.False(b.Instanced));
    }

    [Fact]
    public void UnchangedFramePlanReusesBatchesButNewFrameReplans()
    {
        var a = Mesh("a"); var b = Mesh("b");
        var cache = new BillboardFramePlan();
        var sorted = new[] { Draw(a,.9f),Draw(a,.8f) };
        var first = cache.Get(sorted,true);
        Assert.Same(first, cache.Get(sorted,true));
        Assert.Equal(2,cache.InstancedCount);
        Assert.Equal(new BillboardBatch[] { new(0,1,false),new(1,1,false) },cache.Get([Draw(a,.9f),Draw(b,.8f)],true));
        Assert.Equal(0,cache.InstancedCount);
        Assert.Equal(new BillboardBatch[] { new(0,1,false),new(1,1,false) },cache.Get(sorted,false));
    }
}