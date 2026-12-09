using System.Text.Json;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed partial class test_XYL02DR03A01
{
    [Fact]
    public void AllInputSourcesRoundTripAndProduceIdenticalSamples()
    {
        var session = new XylExperimentSession();
        var property = new XylExperimentProperty(Guid.NewGuid(), "k", XylValue.FromNumber(3));
        var obj = new XylExperimentObject(Guid.NewGuid(), "甲", [property]);
        session.AddObject(Guid.NewGuid(), obj);
        var definition = XylMathModelJson.Deserialize("""
            {"name":"M","inputs":{"a":2,"b":false,"c":1,"d":1,"seq":1,"f":1},"formulas":{"y":"a+if(b,1,0)+c+d+seq+f"},"outputs":["y"]}
            """);
        Guid modelId = Guid.NewGuid(); session.AddModel(new(modelId, "M", XylCompiledMathModel.Compile(definition)));
        var pair = new XylExperimentPair(obj.Id, modelId);
        session.SetInput(pair, "a", new XylExperimentInput.Default());
        session.SetInput(pair, "b", new XylExperimentInput.Fixed(XylValue.FromBoolean(true)));
        session.SetInput(pair, "c", new XylExperimentInput.Bound(obj.Id, property.Id));
        session.SetInput(pair, "d", new XylExperimentInput.Range(1, 3, 1));
        session.SetInput(pair, "seq", new XylExperimentInput.Sequence([XylValue.FromNumber(4), XylValue.FromNumber(5)]));
        session.SetInput(pair, "f", new XylExperimentInput.Uniform(0, 10));
        session.Configure(123, 2, 100);
        var expected = XylExperimentRunner.Run(session.Plan());
        session.AcceptResult(session.State, expected);
        string source = XylExperimentConfigurationJson.Serialize(session.State);
        session.RestoreConfiguration(source);
        Assert.Equal(source, XylExperimentConfigurationJson.Serialize(session.State));
        Assert.Null(session.Result); Assert.False(session.History(false));
        Assert.IsType<XylExperimentInput.Default>(session.InputsFor(pair)["a"]);
        Assert.True(Assert.IsType<XylExperimentInput.Fixed>(session.InputsFor(pair)["b"]).Value.AsBoolean());
        var actual = XylExperimentRunner.Run(session.Plan());
        Assert.Equal(12, actual.Samples.Count);
        Assert.Equal(expected.Samples.Select(item => item.Outputs!["y"].AsNumber()),
            actual.Samples.Select(item => item.Outputs!["y"].AsNumber()));
    }

    [Fact]
    public void EmptyAndUnrunnableDraftsRestoreWithoutRunningAndBadSourcePreservesState()
    {
        var session = new XylExperimentSession();
        string empty = XylExperimentConfigurationJson.Serialize(session.State);
        session.RestoreConfiguration(empty); Assert.Empty(session.State.Models);
        Guid modelId = Guid.NewGuid();
        session.AddModel(new(modelId, "Basic", XylCompiledModel.Compile(Basic(2))));
        var pair = new XylExperimentPair(null, modelId);
        session.SetInput(pair, "x", new XylExperimentInput.Range(1, 3, 0));
        string draft = XylExperimentConfigurationJson.Serialize(session.State);
        session.RestoreConfiguration(draft);
        Assert.Equal(draft, XylExperimentConfigurationJson.Serialize(session.State));
        Assert.Throws<XylModelException>(() => session.Plan());
        var before = session.State;
        Assert.ThrowsAny<JsonException>(() => session.RestoreConfiguration("{"));
        Assert.Same(before, session.State);
        Assert.Throws<XylModelException>(() => session.RestoreConfiguration(draft.Replace("\"version\": 1", "\"version\": 99")));
        Assert.Same(before, session.State);
    }
}