using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR01R04C02ModelAsset
{
    [Fact]
    public void RuntimeCallsRealProjectModelAssetByGuid()
    {
        using var temp = new TestAssetProject(); var project = new ProjectContext();
        project.Create(temp.Root, "Project"); var resources = project.Resources!;
        var definition = XylMathModelJson.Deserialize("""
            {"name":"资产模型","inputs":{"x":2},"formulas":{"y":"x*3"},"outputs":["y"]}
            """);
        string path = resources.CreateXylMathModel("Triple", definition);
        Guid id = resources.ReadIdentity(path)!.Value;
        var model = resources.LoadXylModel(id);
        var session = new SimulationSession(new WorldScene());
        var mechanism = XyrMechanismJson.Deserialize("""{"id":"计算","inputs":{"x":7}}""");
        var results = new List<XyrMechanismExecution>(); session.MechanismExecuted += results.Add;
        session.RegisterMechanism(mechanism, 1, 0, c => c.EvaluateModel(model, c.Inputs));
        session.Start(42); session.Step(); session.Stop();
        Assert.Equal(21d, Assert.Single(results).Result.Outputs["y"].AsNumber());
        Assert.Equal(id, resources.ReadIdentity(path));
    }
}