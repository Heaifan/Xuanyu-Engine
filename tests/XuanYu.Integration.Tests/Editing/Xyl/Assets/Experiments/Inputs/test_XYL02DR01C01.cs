using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02DR01C01
{
    [Fact]
    public void LocalObjectEditingReusesDocumentAndHistoryWithoutChangingOriginal()
    {
        var session = new XylExperimentSession();
        var item = new XylExperimentObject(Guid.NewGuid(), "甲", [new(Guid.NewGuid(), "属性01", XylValue.FromNumber(2))]);
        session.AddObject(Guid.NewGuid(), item); var id = Guid.NewGuid();
        session.AddModel(new(id, "Triple", XylCompiledModel.Compile(new("模型", [new("x", XylValue.FromNumber(3))], [new("y", "3*x")]))));
        double Run() => Assert.Single(XylExperimentRunner.Run(session.Plan()).Samples).Outputs!["y"].AsNumber();
        Assert.Equal(9d, Run());
        session.EditObjectMaterial(item.Id, d => d.EditProperty(item.Id, item.Properties[0].Id, p => p with { Name = "x" }));
        Assert.Equal(6d, Run()); Assert.Equal("属性01", item.Properties[0].Name);
        Assert.True(session.History(false)); Assert.Equal(9d, Run());
        Assert.True(session.History(true)); Assert.Equal(6d, Run());
        session.EditObjectMaterial(item.Id, d => d.SetType(item.Id, item.Properties[0].Id, true));
        Assert.Equal(9d, Run());
        Assert.True(session.History(false)); Assert.Equal(6d, Run());
        session.EditObjectMaterial(item.Id, d => d.EditProperty(item.Id, item.Properties[0].Id, p => p with { Unit = "m" }));
        Assert.Equal(9d, Run());
    }
    [Fact]
    public void LocalModelEditingDoesNotWriteAssetAndUndoRestoresModel()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        var definition = XylMathModelJson.Deserialize("""{"name":"Triple","inputs":{"x":3},"formulas":{"y":"3*x"},"outputs":["y"]}""");
        string path = resources.CreateXylMathModel("Triple", definition); string before = File.ReadAllText(path);
        var session = new XylExperimentSession(); session.AddModel(resources, path); Guid id = session.State.Models[0].AssetId;
        var changed = definition with { Formulas = [new("y", "4*x")] };
        session.ReplaceModelMaterial(id, resources.CompileXylMathModel(changed, id));
        double Run() => Assert.Single(XylExperimentRunner.Run(session.Plan()).Samples).Outputs!["y"].AsNumber();
        Assert.Equal(12d, Run()); Assert.Equal(before, File.ReadAllText(path));
        Assert.True(session.History(false)); Assert.Equal(9d, Run());
        Assert.True(session.History(true)); Assert.Equal(12d, Run());
    }
    [Fact]
    public void SignedLayoutPositionsSurviveMatchAndProjectReopen()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var definition = XylMathModelJson.Deserialize("""{"name":"M","inputs":{"x":3},"formulas":{"y":"3*x"},"outputs":["y"]}""");
        var graph = XylMathGraph.Build(definition);
        var nodes = XylMathLayoutStore.Match(graph, [new(XylMathNodeKind.Input, "x", -240, -120),
            new(XylMathNodeKind.Formula, "y", 50, -100), new(XylMathNodeKind.Output, "y", double.NaN, 0)]);
        Assert.Equal(2, nodes.Length); Assert.Equal(-240d, nodes[0].X); Assert.Equal(-120d, nodes[0].Y);
        context.SetXylWorkspace(new([], [], null, null)); Guid id = Guid.NewGuid();
        XylMathLayoutStore.Save(context, id, new(true, nodes)); context.Close(); context.Open(temp.Root);
        Assert.Equal(nodes, XylMathLayoutStore.Read(context, id)!.Nodes);
    }
}