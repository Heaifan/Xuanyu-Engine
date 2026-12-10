using XuanYu.Editor.Pages;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR01R03C03 : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"XYR-R03C03-{Guid.NewGuid():N}");

    [Theory]
    [InlineData(0UL)]
    [InlineData(18446744073709551615UL)]
    public void FixedSeedPersistsAndControlsRealPlay(ulong seed)
    {
        var wb = new Workbench();
        wb.CreateProject(_root, "随机试验", r => r.AppendStarterResources(null));
        Assert.Null(wb.SimulationSeed);
        wb.SetSimulationSeed(seed);
        var scene = wb.ActiveSceneId;
        wb.StartSimulation();
        Assert.Equal(seed, wb.Simulation.Random.Seed);
        ulong first = wb.Simulation.Random.GetStream("test").NextUInt64();
        Assert.Throws<InvalidOperationException>(() => wb.SetSimulationSeed(null));
        Assert.Equal((ulong?)seed, wb.SimulationSeed);
        wb.StopSimulation(); wb.CloseProject();
        var reopened = new Workbench(); reopened.OpenProject(_root);
        Assert.Equal(scene, reopened.ActiveSceneId);
        Assert.Equal((ulong?)seed, reopened.SimulationSeed);
        reopened.StartSimulation();
        Assert.Equal(seed, reopened.Simulation.Random.Seed);
        Assert.Equal(first, reopened.Simulation.Random.GetStream("test").NextUInt64());
        reopened.StopSimulation(); reopened.CloseProject();
    }

    [Fact]
    public void AutomaticModeAndProjectIsolationPersist()
    {
        var wb = new Workbench();
        string a = Path.Combine(_root, "A"), b = Path.Combine(_root, "B");
        wb.CreateProject(a, "甲", r => r.AppendStarterResources(null));
        wb.SetSimulationSeed(42);
        wb.CloseProject();
        wb.CreateProject(b, "乙", r => r.AppendStarterResources(null));
        Assert.Null(wb.SimulationSeed);
        wb.StartSimulation();
        ulong actual = wb.Simulation.Random.Seed;
        Assert.Null(wb.SimulationSeed);
        wb.StopSimulation();
        wb.SetSimulationSeed(actual);
        wb.StartSimulation(); Assert.Equal(actual, wb.Simulation.Random.Seed);
        wb.StopSimulation(); wb.SetSimulationSeed(null); wb.CloseProject();
        wb.OpenProject(b); Assert.Null(wb.SimulationSeed); wb.CloseProject();
        wb.OpenProject(a); Assert.Equal((ulong?)42UL, wb.SimulationSeed); wb.CloseProject();
    }

    public void Dispose() { if (Directory.Exists(_root)) Directory.Delete(_root, true); }
}