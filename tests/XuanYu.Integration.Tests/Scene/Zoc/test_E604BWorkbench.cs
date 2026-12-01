using System.Numerics;
using Xunit;
using XuanYu.Editor.Pages;
using XuanYu.World.Ecs;

namespace XuanYu.Integration.Tests;

public sealed class test_E604BWorkbench
{
    [Fact]
    public void Workbench_LocalViewportUsesCachedOverlayAndRunningWorld()
    {
        var wb = new Workbench(PageId.World, use3D: true);
        var id = wb.Scene.CreateCube().Id;
        wb.Scene.Select(id);
        wb.AssignSelectedZoc(false);
        var initial = wb.World.GetSpatialPosition(id);
        var a = Assert.Single(wb.ViewportDraws(800, 600), d => d.IsSurfaceOverlay);
        var b = Assert.Single(wb.ViewportDraws(900, 600), d => d.IsSurfaceOverlay);
        Assert.Same(a.Mesh, b.Mesh);
        wb.StartSimulation();
        wb.Simulation.RunningWorld!.SetSpatialPosition(id,
            SpatialPosition.FromLocal(initial.X + 80, initial.Y, initial.Z));
        var c = Assert.Single(wb.ViewportDraws(800, 600), d => d.IsSurfaceOverlay);
        Assert.NotSame(a.Mesh, c.Mesh);
        Assert.Equal(initial, wb.World.GetSpatialPosition(id));
        wb.StopSimulation();
        Assert.Equal(1, wb.ReadZoc().First.SourceCount);
        wb.ToggleZoc();
        Assert.DoesNotContain(wb.ViewportDraws(800, 600), d => d.IsSurfaceOverlay);
    }

    [Fact]
    public void Workbench_UndoAndRedoRestoreDerivedMask()
    {
        var wb = new Workbench(PageId.World, use3D: true);
        var id = wb.Scene.CreateCube().Id;
        wb.Scene.Select(id);
        wb.AssignSelectedZoc(false);
        var before = wb.ReadZoc().First.Mask;
        var transform = wb.World.Find(id)!.Transform;
        wb.Scene.SetTransform(id, transform with { Position = transform.Position + new Vector3(80, 0, 0) });
        var after = wb.ReadZoc().First.Mask;
        Assert.False(before.Cells.SetEquals(after.Cells));
        wb.Scene.UndoTransform();
        Assert.True(before.Cells.SetEquals(wb.ReadZoc().First.Mask.Cells));
        wb.Scene.RedoTransform();
        Assert.True(after.Cells.SetEquals(wb.ReadZoc().First.Mask.Cells));
    }

    [Fact]
    public void LocalUnitStartsAtZeroAboveFlatSurfaceEvenWhenCameraTargetIsRaised()
    {
        var wb = new Workbench(PageId.World, use3D: true);
        wb.ResizeLocalTerrain(1000f, 1000f, 5f);
        wb.Scene.Camera!.Focus(0d, 0d, 30d);
        string svg = Path.Combine(Path.GetTempPath(), $"zoc-{Guid.NewGuid():N}.svg");
        try
        {
            File.WriteAllText(svg, "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 10 10\"><rect width=\"10\" height=\"10\"/></svg>");
            var item = wb.CreateLocalUnit(svg);
            Assert.Equal(0d, wb.World.GetSpatialPosition(item.Id).Z);
        }
        finally { File.Delete(svg); }
    }
}