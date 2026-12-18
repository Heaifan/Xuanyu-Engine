using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed partial class test_XYL02CR02C03B02A
{
    [Fact]
    public void RejectedEditsPreserveDefinitionAndConnections()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; var session = new XylCompositeEditSession();
        Guid a = session.AddFormula(resources, "A", new("y", "x*2"), [new("x", XylValue.FromNumber(3))]);
        Guid b = session.AddFormula(resources, "B", new("y", "x*2"));
        Guid flag = session.AddFormula(resources, "Bool", new("flag", "x>0", true));
        session.SetBinding(resources, b, "x", new(a, "y"));
        session.SetOutput(resources, new("result", new(b, "y")));
        string before = session.Source;
        Assert.Throws<XylModelException>(() => session.SetBinding(resources, a, "x", new(b, "y")));
        Assert.Throws<XylModelException>(() => session.SetBinding(resources, b, "x", new(flag, "flag")));
        Assert.Throws<XylModelException>(() => session.SetFormula(resources, b, new("y", "z*2")));
        Assert.Throws<XylModelException>(() => session.SetFormula(resources, a, new("z", "x*2")));
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => session.ApplySource(resources, "{"));
        Assert.Equal(before, session.Source);
        Assert.Equal(12d, Result(session, resources));
        session.SetBinding(resources, b, "x", null);
        session.SetFormula(resources, b, new("y", "z*2"), [new("z", XylValue.FromNumber(4))]);
        Assert.Equal(8d, Result(session, resources));
        var copy = new XylCompositeEditSession(); Assert.True(copy.ApplySource(resources, session.Source));
        Assert.Equal(8d, Result(copy, resources));
        Assert.True(copy.ApplySource(resources, copy.Source.Replace("z*2", "z*3")));
        Assert.Equal(12d, Result(copy, resources));
        Assert.True(copy.Undo()); Assert.Equal(8d, Result(copy, resources));
    }

    [Fact]
    public void RepeatedReferenceInstancesHaveIndependentInputsAndLegacyRoundTrip()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; var session = new XylCompositeEditSession();
        string basic = resources.CreateXylModel("Double", new("Double", [new("x", XylValue.FromNumber(3))], [new("y", "x*2")]));
        Guid assetId = resources.ReadIdentity(basic)!.Value;
        Guid a = session.AddStep(resources, assetId, "A"), b = session.AddStep(resources, assetId, "B");
        session.Apply(resources, session.Definition with { Parameters = [new("p", XylValue.FromNumber(5))] });
        session.SetBinding(resources, b, "x", new(null, "p"));
        session.SetOutput(resources, new("first", new(a, "y")));
        session.SetOutput(resources, new("second", new(b, "y")));
        Assert.NotEqual(a, b);
        var trace = session.Evaluate(resources);
        Assert.Equal(6d, trace.Values["first"].AsNumber());
        Assert.Equal(10d, trace.Values["second"].AsNumber());
        Assert.All(trace.Steps, s => Assert.False(s.IsInlineFormula));
        Assert.Contains("0.1.0", session.Source);
        Assert.DoesNotContain("inlineFormula", session.Source);
        string path = session.Save(resources, "Legacy");
        var copy = new XylCompositeEditSession(); copy.Open(resources, path);
        Assert.Equal(session.Source, copy.Source);
        Assert.Equal(10d, copy.Evaluate(resources).Values["second"].AsNumber());
    }
}