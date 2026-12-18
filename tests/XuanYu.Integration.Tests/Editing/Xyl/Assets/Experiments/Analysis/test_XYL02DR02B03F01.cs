using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02DR02B03F01
{
    [Fact]
    public void PreviewAndBatchCommitUseRealPlanAndOneUndo()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var session = Create(context.Resources!);
        var ids = session.State.Objects.Select(o => (Guid?)o.Object.Id).ToArray();
        var modelId = Assert.Single(session.State.Models).InstanceId;
        var before = session.State;
        var changes = Scan();
        Assert.Equal(12, session.PreviewBatchInputs(modelId, ids, changes).PlannedRuns);
        Assert.Same(before, session.State);
        Assert.Equal(2, session.Plan().PlannedRuns);
        session.ApplyBatchInputs(modelId, ids, changes);
        var result = XylExperimentRunner.Run(session.Plan());
        Assert.Equal(12, result.Samples.Count);
        Assert.All(result.Samples, s => Assert.Equal(s.Inputs["a"].AsNumber() * s.Inputs["b"].AsNumber(), s.Outputs!["z"].AsNumber()));
        Assert.True(session.History(false)); Assert.Same(before, session.State);
        Assert.True(session.History(true)); Assert.Equal(12, session.Plan().PlannedRuns);
    }

    [Fact]
    public void SelectedScopeResetAndInvalidBatchPreserveOtherInputs()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var session = Create(context.Resources!);
        var ids = session.State.Objects.Select(o => (Guid?)o.Object.Id).ToArray();
        var modelId = Assert.Single(session.State.Models).InstanceId;
        session.ApplyBatchInputs(modelId, ids, Scan());
        var before = session.State;
        var reset = new Dictionary<string, XylExperimentInput?> { ["a"] = null };
        Assert.Equal(8, session.PreviewBatchInputs(modelId, [ids[0]], reset).PlannedRuns);
        var invalid = new Dictionary<string, XylExperimentInput?> { ["a"] = new XylExperimentInput.Range(1, 3, 0), ["b"] = null };
        Assert.Throws<XylModelException>(() => session.ApplyBatchInputs(modelId, ids, invalid));
        Assert.Same(before, session.State);
        session.ApplyBatchInputs(modelId, [ids[0]], reset);
        Assert.Equal(8, session.Plan().PlannedRuns);
        Assert.False(session.InputsFor(new(ids[0], modelId)).ContainsKey("a"));
        Assert.True(session.InputsFor(new(ids[0], modelId)).ContainsKey("b"));
        Assert.True(session.InputsFor(new(ids[1], modelId)).ContainsKey("a"));
        Assert.True(session.History(false)); Assert.Same(before, session.State);
    }

    private static XylExperimentSession Create(ProjectResources resources)
    {
        var session = new XylExperimentSession();
        foreach (string name in new[] { "甲", "乙" })
        {
            string path = resources.CreateXylObject(name, new XylExperimentObject(Guid.NewGuid(), name, []));
            session.AddObject(resources, path);
        }
        var definition = XylMathModelJson.Deserialize("""{"name":"M","inputs":{"a":1,"b":1},"formulas":{"z":"a*b"},"outputs":["z"]}""");
        session.AddModel(resources, resources.CreateXylMathModel("M", definition));
        return session;
    }

    private static Dictionary<string, XylExperimentInput?> Scan() => new()
    { ["a"] = new XylExperimentInput.Range(1, 3, 1), ["b"] = new XylExperimentInput.Range(1, 2, 1) };
}