using Xunit;
using XuanYu.Editor.Xys;

namespace XuanYu.World.Tests;

public sealed class test_XYS01SourceIndex
{
    private const string Source = """
        {"format":"XYS","version":"0.2.0","types":[
          {"id":"type.status","name":"状态","kind":"enum","members":[{"name":"中文","id":"idle","value":0}]}],
          "properties":[{"id":"property.name","name":"名称","type":"String","default":"先"}],
          "components":[
          {"id":"cmp.first","name":"中文😀","properties":[{"ref":"property.name"}]},
          {"name":"第二个","properties":[{"ref":"property.n\u0061me","default":"后"}],"id":"cmp.second"}],
          "templates":[]}
        """;

    [Fact]
    public void Find_UsesResourceAndPropertyIdentityWithActualSourceOffsets()
    {
        var doc = new XysEditDocument(); doc.ApplySource(Source);
        var first = XysSourceIndex.Find(Source,"components","cmp.first","property.name","properties")!.Value;
        var second = XysSourceIndex.Find(Source,"components","cmp.second","property.name","properties")!.Value;
        Assert.Equal("\"ref\":\"property.name\"", Source.Substring(first.Start, first.Length));
        Assert.Equal("\"ref\":\"property.n\\u0061me\"", Source.Substring(second.Start, second.Length));
        Assert.True(first.Start < second.Start);
        var resource = XysSourceIndex.Find(Source,"components","cmp.second")!.Value;
        Assert.Equal("\"id\":\"cmp.second\"", Source.Substring(resource.Start, resource.Length));
    }
    [Fact]
    public void Find_TracksFormattedSourceAndEnumMembers()
    {
        var doc = new XysEditDocument(); doc.ApplySource(Source); string formatted = doc.Source;
        var span = XysSourceIndex.Find(formatted,"types","type.status","idle")!.Value;
        Assert.Equal("\"id\": \"idle\"", formatted.Substring(span.Start, span.Length));
        Assert.Null(XysSourceIndex.Find(formatted,"components","cmp.second","missing","properties"));
        Assert.Null(XysSourceIndex.Find(formatted,"templates","cmp.second"));
    }
}