using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02DR01C02AF02
{
    [Fact]
    public void ConnectChangesOnlySourcePairAndUndoRedoUseRealRunner()
    {
        var (session, a, b, model) = Create("属性01");
        var pair = new XylExperimentPair(b.Id, model);
        session.ConnectObjectBinding(a.Id, a.Properties[0].Id, model, "x");
        Assert.Empty(session.InputsFor(pair)); Assert.Equal(new[] { 6d, 9d }, Run(session));
        Assert.True(session.History(false)); Assert.Equal(new[] { 9d, 9d }, Run(session));
        Assert.True(session.History(true)); Assert.Equal(new[] { 6d, 9d }, Run(session));
        session.ConnectObjectBinding(b.Id, b.Properties[0].Id, model, "x");
        Assert.Equal(new[] { 6d, 15d }, Run(session));
        session.DisconnectObjectBinding(a.Id, a.Properties[0].Id, model, "x");
        Assert.Equal(new[] { 9d, 15d }, Run(session));
    }

    [Fact]
    public void DisconnectSharedWireIsAtomicAndSuppressesAutomaticBinding()
    {
        var (session, a, b, model) = Create("x");
        var first = new XylExperimentPair(a.Id, model); var second = new XylExperimentPair(b.Id, model);
        session.SetInput(second, "x", new XylExperimentInput.Bound(a.Id, a.Properties[0].Id));
        Assert.Equal(new[] { 6d, 6d }, Run(session));
        session.DisconnectObjectBinding(a.Id, a.Properties[0].Id, model, "x");
        Assert.IsType<XylExperimentInput.Default>(session.InputsFor(first)["x"]);
        Assert.IsType<XylExperimentInput.Default>(session.InputsFor(second)["x"]);
        Assert.Equal(new[] { 9d, 9d }, Run(session));
        Assert.True(session.History(false)); Assert.Equal(new[] { 6d, 6d }, Run(session));
        Assert.True(session.History(true)); Assert.Equal(new[] { 9d, 9d }, Run(session));
        session.ResetInput(first, "x"); Assert.Equal(new[] { 6d, 9d }, Run(session));
    }

    [Fact]
    public void IncompatibleDragDoesNotChangeSession()
    {
        var (session, a, _, model) = Create("x");
        session.EditObjectMaterial(a.Id, d => d.SetType(a.Id, a.Properties[0].Id, true));
        var before = session.State;
        Assert.Throws<InvalidOperationException>(() => session.ConnectObjectBinding(a.Id, a.Properties[0].Id, model, "x"));
        Assert.Same(before, session.State);
    }

    private static (XylExperimentSession, XylExperimentObject, XylExperimentObject, Guid) Create(string name)
    {
        var session = new XylExperimentSession();
        var a = new XylExperimentObject(Guid.NewGuid(), "甲", [new(Guid.NewGuid(), name, XylValue.FromNumber(2))]);
        var b = new XylExperimentObject(Guid.NewGuid(), "乙", [new(Guid.NewGuid(), name, XylValue.FromNumber(5))]);
        session.AddObject(Guid.NewGuid(), a); session.AddObject(Guid.NewGuid(), b); Guid model = Guid.NewGuid();
        session.AddModel(new(model, "Triple", XylCompiledModel.Compile(new("Triple", [new("x", XylValue.FromNumber(3))], [new("y", "3*x")]))));
        return (session, a, b, model);
    }
    private static double[] Run(XylExperimentSession session) => XylExperimentRunner.Run(session.Plan()).Samples
        .Select(s => s.Outputs!["y"].AsNumber()).ToArray();
}