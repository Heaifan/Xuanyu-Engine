using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02DR01C02B01
{
    [Fact]
    public void ProfessionalModelDraftIsIndependentAndApplyPreservesHistoricalResult()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        var definition = XylMathModelJson.Deserialize("""{"name":"Double","inputs":{"x":3},"formulas":{"y":"3*x"},"outputs":["y"]}""");
        string path = resources.CreateXylMathModel("Double", definition);
        string before = File.ReadAllText(path);
        var session = new XylExperimentSession(); session.AddModel(resources, path);
        var entry = session.State.Models.Single(); var model = Assert.IsType<XylCompiledMathModel>(entry.Model);
        foreach (int value in new[] { 2, 5 })
            session.AddObject(Guid.NewGuid(), new(Guid.NewGuid(), "Object" + value,
                [new(Guid.NewGuid(), "x", XylValue.FromNumber(value))]));
        var baseline = session.State;
        var previous = XylExperimentRunner.Run(session.Plan()); session.AcceptResult(baseline, previous);
        Assert.Equal(new[] { 6d, 15d }, Values(previous));
        var originalEditor = new XylMathEditSession(); originalEditor.Open(entry.AssetId, model);
        originalEditor.ApplyDefinition(definition with { Formulas = [new("y", "5*x")] });
        var draft = new XylMathEditSession(); draft.Open(entry.AssetId, model);
        draft.ApplyDefinition(definition with { Formulas = [new("y", "4*x")] });
        Assert.Same(baseline, session.State); Assert.False(session.ResultIsStale);
        Assert.True(draft.Undo()); Assert.True(draft.Redo());
        session.ReplaceModelMaterial(entry.AssetId, resources.CompileXylMathModel(draft.Definition, entry.AssetId));
        Assert.Equal(new[] { 8d, 20d }, Values(XylExperimentRunner.Run(session.Plan())));
        Assert.Same(previous, session.Result); Assert.Same(baseline, session.ResultState); Assert.True(session.ResultIsStale);
        Assert.True(session.History(false)); Assert.Same(baseline, session.State); Assert.False(session.ResultIsStale);
        Assert.True(session.History(true)); Assert.True(session.ResultIsStale);
        Assert.Equal(new[] { 8d, 20d }, Values(XylExperimentRunner.Run(session.Plan())));
        Assert.Equal("5*x", originalEditor.Definition.Formulas.Single().Expression);
        Assert.Equal(before, File.ReadAllText(path));
    }
    private static double[] Values(XylExperimentResult result) =>
        result.Samples.Select(s => s.Outputs!["y"].AsNumber()).ToArray();
}