using System.Text.Json;
using Xunit;
using XuanYu.Editor.Xyl;

namespace XuanYu.World.Tests;

public sealed class test_XYL02BR01AObjectSource
{
    private const string A = "d4b3c6f2-1111-2222-3333-444455556666";
    private const string P = "11111111-2222-3333-4444-555555555555";
    private const string Q = "66666666-7777-8888-9999-aaaaaaaaaaaa";
    private const string Sample = """
        {"id":"d4b3c6f2-1111-2222-3333-444455556666","name":"对象甲","description":"来源",
         "properties":[{"id":"11111111-2222-3333-4444-555555555555","name":"质量","value":10,"unit":"kg"},
          {"id":"66666666-7777-8888-9999-aaaaaaaaaaaa","name":"启用","value":true}]}
        """;

    [Fact]
    public void SourceAndGuiRoundTripPreservesIdentityAndTypes()
    {
        var doc = new XylObjectEditDocument(); doc.ApplySource(Sample);
        Guid id = Guid.Parse(A), p = Guid.Parse(P), q = Guid.Parse(Q);
        Assert.Equal("来源", doc.Get(id).Description);
        Assert.Equal(10d, doc.GetProperty(id, p).Value.AsNumber());
        Assert.True(doc.GetProperty(id, q).Value.AsBoolean());
        doc.SetValue(id, p, "12.5"); doc.EditProperty(id, p, x => x with { Unit = "g", Description = "已修改" });
        var restored = new XylObjectEditDocument(); restored.ApplySource(doc.Source);
        Assert.Equal(doc.Source, restored.Source);
        Assert.Equal(12.5d, restored.GetProperty(id, p).Value.AsNumber());
        Assert.Equal("g", restored.GetProperty(id, p).Unit);
        Assert.Equal("已修改", restored.GetProperty(id, p).Description);
        Assert.True(restored.GetProperty(id, q).Value.AsBoolean());
    }
    [Fact]
    public void SingleUpsertsAndCollectionReplaces()
    {
        var doc = new XylObjectEditDocument(); var other = doc.AddObject();
        doc.ApplySource(Sample); Assert.Equal(2, doc.Objects.Count);
        doc.ApplySource(Sample.Replace("对象甲", "对象乙"));
        Assert.Equal(2, doc.Objects.Count); Assert.Equal("对象乙", doc.Get(Guid.Parse(A)).Name);
        Assert.Equal(other, doc.Get(other).Id);
        doc.ApplySource("{\"objects\":[" + Sample + "]}");
        Assert.Equal(Guid.Parse(A), Assert.Single(doc.Objects).Id);
        doc.ApplySource("{\"objects\":[]}"); Assert.Empty(doc.Objects);
    }
    [Fact]
    public void InvalidSingleOrCollectionKeepsPreviousData()
    {
        var doc = new XylObjectEditDocument(); doc.ApplySource(Sample); var other = doc.AddObject();
        string before = doc.Source; var accepted = doc.Get(Guid.Parse(A));
        Assert.ThrowsAny<JsonException>(() => doc.ApplySource("{"));
        Assert.ThrowsAny<JsonException>(() => doc.ApplySource(Sample.Replace("10,", "\"bad\",")));
        Assert.Throws<ArgumentException>(() => doc.ApplySource(Sample.Replace("质量", "启用")));
        Assert.Throws<InvalidOperationException>(() => doc.ApplySource("{\"objects\":[" + Sample + "," + Sample + "]}"));
        Assert.Equal(before, doc.Source); Assert.Same(accepted, doc.Get(Guid.Parse(A)));
        Assert.Equal(other, doc.Get(other).Id);
    }
}
