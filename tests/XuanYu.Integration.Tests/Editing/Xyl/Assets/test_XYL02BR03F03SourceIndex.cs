using Xunit;
using XuanYu.Editor.Source;
using XuanYu.Editor.Xyl;

namespace XuanYu.World.Tests;

public sealed class test_XYL02BR03F03SourceIndex
{
    [Fact]
    public void SameNameDifferentOwnersAndUnicode()
    {
        var doc = new XylObjectEditDocument(); var a = doc.AddObject(); var b = doc.AddObject();
        var p = doc.AddProperty(a); var q = doc.AddProperty(b);
        doc.Rename(a, "甲😀"); doc.Rename(b, "乙"); doc.SetValue(b, q, "100");
        var index = new JsonSourceIndex(doc.Source);
        var owner = index.Item(["objects"], b.ToString())!;
        var property = index.Item([..owner, "properties"], q.ToString())!;
        var range = index.Find([..property, "value"])!;
        Assert.Contains("100", index.Text(range));
        Assert.Equal(property.Append("value").ToArray(), index.At(range.Start)!.Path);
        Assert.Equal(b.ToString(), index.Identity(owner));
        Assert.Null(index.Item([..owner, "properties"], p.ToString()));
    }
    [Fact]
    public void SingleObjectAndCompactSource()
    {
        const string source = "{\"id\":\"a\",\"properties\":[{\"id\":\"p\",\"name\":\"中文\",\"value\":true}]}";
        var index = new JsonSourceIndex(source); var path = index.Item(["properties"], "p")!;
        var range = index.Find([..path, "value"])!;
        Assert.Equal("a", index.Identity([])); Assert.Equal("\"value\":true", index.Text(range));
        Assert.Equal(path.Append("value").ToArray(), index.At(source.IndexOf("true", StringComparison.Ordinal))!.Path);
    }
    [Fact]
    public void XysReferenceAndChangedField()
    {
        const string source = "{\"templates\":[{\"id\":\"tpl.a\",\"components\":[{\"ref\":\"cmp.a\",\"values\":{\"property.mass\":10}}]}]}";
        var previous = new JsonSourceIndex(source); var index = new JsonSourceIndex(source.Replace(":10", ":100"));
        var owner = index.Item(["templates"], "tpl.a")!;
        var component = index.Item([..owner, "components"], "cmp.a", "ref")!;
        var changed = index.Changed(previous, component)!;
        Assert.Equal(component.Concat(new[] { "values", "property.mass" }).ToArray(), changed.Path);
        Assert.Contains("100", index.Text(changed));
    }
}