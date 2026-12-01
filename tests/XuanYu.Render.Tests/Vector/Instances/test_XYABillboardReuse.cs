using System.Numerics;
using XuanYu.Render;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYABillboardReuse
{
    private const string Asset = "asset/test/revision";
    private static RenderMesh Mesh(float x, string asset = Asset, uint[]? indices = null) =>
        new(asset, new float[] { x,0,0,1,1,1,1, x+1,0,0,1,1,1,1, x,1,0,1,1,1,1 },
            indices ?? []);
    private static RenderDraw Draw(RenderMesh mesh) =>
        new(mesh, Matrix4x4.Identity, true, false) { IsBillboard = true };

    [Fact]
    public void ChangedPoseReusesInactiveMeshOfSameRevision()
    {
        var old = Mesh(0); var next = Mesh(1);
        Assert.Same(old, BillboardMeshReuse.Find(Draw(next), new HashSet<RenderMesh> { next }, [old]));
    }

    [Fact]
    public void SimultaneousPoseCannotBeOverwritten()
    {
        var activePose = Mesh(0); var spare = Mesh(1); var next = Mesh(2);
        var active = new HashSet<RenderMesh> { activePose, next };
        Assert.Same(spare, BillboardMeshReuse.Find(Draw(next), active, [activePose, spare]));
        Assert.Null(BillboardMeshReuse.Find(Draw(next), active, [activePose]));
    }

    [Fact]
    public void RevisionVertexCountAndIndexChangesRequireNewBuffer()
    {
        var old = Mesh(0);
        var bigger = new RenderMesh(Asset, old.Vertices.ToArray().Concat(old.Vertices.ToArray()).ToArray());
        foreach (var next in new[] { Mesh(1, "asset/test/new"), bigger, Mesh(1, indices: [0,1,2]) })
            Assert.Null(BillboardMeshReuse.Find(Draw(next), new HashSet<RenderMesh> { next }, [old]));
        var indexed = Mesh(0, indices: [0,1,2]); var reordered = Mesh(1, indices: [2,1,0]);
        Assert.Null(BillboardMeshReuse.Find(Draw(reordered), new HashSet<RenderMesh> { reordered }, [indexed]));
    }

    [Fact]
    public void NonBillboardAndDemUvStayOutOfReuse()
    {
        var old = Mesh(0); var next = Mesh(1);
        var active = new HashSet<RenderMesh> { next };
        Assert.Null(BillboardMeshReuse.Find(Draw(next) with { IsBillboard = false }, active, [old]));
        Assert.Null(BillboardMeshReuse.Find(Draw(next) with { DemUV = new float[6] }, active, [old]));
    }
}