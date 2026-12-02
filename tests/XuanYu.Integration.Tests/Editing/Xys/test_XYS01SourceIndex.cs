using Xunit;
using XuanYu.Editor.Xys;

namespace XuanYu.World.Tests;

public sealed class test_XYS01SourceIndex
{
    private const string Source = """
        {"format":"XYS","version":"0.1.0","types":[
          {"id":"type.status","name":"状态","kind":"enum","members":[{"name":"中文","id":"idle","value":0}]}],
          "components":[
          {"id":"cmp.first","name":"中文😀","fields":[{"id":"name","name":"名称","type":"String","default":"先"}]},
          {"name":"第二个","fields":[{"name":"别名","type":"String","default":"后","id":"n\u0061me"}],"id":"cmp.second"}],
          "relationTypes":[],"templates":[]}
        """;

    [Fact]
    public void Find_UsesResourceAndFieldIdentityWithActualSourceOffsets()
    {
        var doc = new XysEditDocument(); doc.ApplySource(Source);
        var first = XysSourceIndex.Find(Source, "components", "cmp.first", "name")!.Value;
        var second = XysSourceIndex.Find(Source, "components", "cmp.second", "name")!.Value;
        Assert.Equal("\"id\":\"name\"", Source.Substring(first.Start, first.Length));
        Assert.Equal("\"id\":\"n\\u0061me\"", Source.Substring(second.Start, second.Length));
        Assert.True(first.Start < second.Start);
        var resource = XysSourceIndex.Find(Source, "components", "cmp.second")!.Value;
        Assert.Equal("\"id\":\"cmp.second\"", Source.Substring(resource.Start, resource.Length));
    }

    [Fact]
    public void Find_TracksFormattedSourceAndEnumMembers()
    {
        var doc = new XysEditDocument(); doc.ApplySource(Source);
        string formatted = doc.Source;
        var span = XysSourceIndex.Find(formatted, "types", "type.status", "idle")!.Value;
        Assert.Equal("\"id\": \"idle\"", formatted.Substring(span.Start, span.Length));
        Assert.Null(XysSourceIndex.Find(formatted, "components", "cmp.second", "missing"));
        Assert.Null(XysSourceIndex.Find(formatted, "templates", "cmp.second"));
    }
}