using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02DR03B01
{
    [Fact]
    public void RunRecordsRoundTripAndRetainIndependentConfigurations()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; var session = Session(); var history = new XylExperimentHistory();
        Run(session, history); Guid first = history.Active!.Info.Id;
        session.Configure(77, 2, 100); Run(session, history); Guid second = history.Active!.Info.Id;
        history.Rename(first, "基线"); history.SetPinned(first, true);
        string path = resources.CreateXylExperiment("History", history.Capture(session, XylExperimentLayout.Default));
        var (id, asset) = resources.OpenXylExperiment(path); var loaded = new XylExperimentHistory(); loaded.Restore(asset);
        Assert.Equal(2, loaded.Records.Count); Assert.Equal(second, loaded.Active!.Info.Id);
        loaded.Select(first); var record = loaded.Active!;
        Assert.Equal("基线", record.Info.Name); Assert.True(record.Info.Pinned); Assert.Equal(42, record.Configuration.Seed);
        Assert.Equal(6d, Assert.Single(record.Result.Samples).Outputs!["y"].AsNumber());
        Assert.Throws<InvalidOperationException>(() => loaded.Remove(first));
        session.RestoreConfiguration(asset.Configuration); session.AcceptResult(record.Configuration, record.Result);
        Assert.True(session.ResultIsStale); loaded.SetPinned(first, false); loaded.Remove(first);
        Assert.Equal(second, loaded.Active!.Info.Id);
        session.AcceptResult(session.State, loaded.Active.Result);
        resources.UpdateXylExperiment(id, loaded.Capture(session, XylExperimentLayout.Default));
        var reopened = new XylExperimentHistory(); reopened.Restore(resources.OpenXylExperiment(path).Asset);
        Assert.Equal(second, Assert.Single(reopened.Records).Info.Id);
        Assert.Equal(2, reopened.Active!.Result.Samples.Count);
    }

    [Fact]
    public void LegacyResultBecomesOneRecordAndDeletionClearsResult()
    {
        var session = Session(); var result = XylExperimentRunner.Run(session.Plan());
        var old = new XylExperimentAsset(session.State, XylExperimentLayout.Default, result);
        var history = new XylExperimentHistory(); history.Restore(XylExperimentAssetJson.Deserialize(XylExperimentAssetJson.Serialize(old)));
        var record = Assert.Single(history.Records); Assert.Null(record.Info.CreatedAt);
        history.Remove(record.Info.Id); session.ClearResult();
        var restored = XylExperimentAssetJson.Deserialize(XylExperimentAssetJson.Serialize(history.Capture(session, XylExperimentLayout.Default)));
        Assert.Null(restored.Result); Assert.Empty(restored.History!);
        Assert.Single(restored.Configuration.Models);
    }

    private static XylExperimentSession Session()
    {
        var session = new XylExperimentSession();
        var model = XylCompiledModel.Compile(new("Double", [new("x", XylValue.FromNumber(3))], [new("y", "x*2")]));
        session.AddModel(new(Guid.NewGuid(), "Double", model)); return session;
    }

    private static void Run(XylExperimentSession session, XylExperimentHistory history)
    {
        var result = XylExperimentRunner.Run(session.Plan());
        history.Append(session.State, result, DateTimeOffset.UtcNow); session.AcceptResult(session.State, result);
    }
}