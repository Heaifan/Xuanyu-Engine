using Xunit;
using XuanYu.Editor.Xyl;

namespace XuanYu.World.Tests;

public sealed class test_XYL02BR01ObjectEditor
{
    [Fact]
    public void ObjectsAndPropertiesCanBeEditedIndependently()
    {
        var doc = new XylObjectEditDocument(); var a = doc.AddObject(); var b = doc.AddObject();
        var p = doc.AddProperty(a); var q = doc.AddProperty(a); var other = doc.AddProperty(b);
        doc.Rename(a, "样本甲"); doc.Describe(a, "来源");
        doc.EditProperty(a, p, x => x with { Name = "速度", Unit = "m/s", Description = "实测" });
        doc.SetValue(a, p, "12.5"); doc.SetType(a, q, true); doc.SetValue(a, q, "true");
        Assert.Equal("样本甲", doc.Get(a).Name); Assert.Equal("来源", doc.Get(a).Description);
        var item = doc.GetProperty(a, p);
        Assert.Equal(p, item.Id); Assert.Equal("速度", item.Name); Assert.Equal("m/s", item.Unit);
        Assert.Equal("实测", item.Description); Assert.Equal(12.5, item.Value.AsNumber());
        Assert.True(doc.GetProperty(a, q).Value.AsBoolean());
        Assert.Equal(0d, doc.GetProperty(b, other).Value.AsNumber());
        doc.RemoveProperty(a, p); Assert.Single(doc.Get(a).Properties);
        doc.RemoveObject(a); Assert.Equal(b, Assert.Single(doc.Objects).Id);
    }
    [Fact]
    public void InvalidEditsKeepAcceptedSnapshot()
    {
        var doc = new XylObjectEditDocument(); var id = doc.AddObject();
        var p = doc.AddProperty(id); var q = doc.AddProperty(id);
        doc.SetValue(id, p, "12"); var snapshot = doc.Get(id);
        Assert.Throws<FormatException>(() => doc.SetValue(id, p, "true"));
        Assert.ThrowsAny<Exception>(() => doc.SetValue(id, p, "Infinity"));
        Assert.Throws<ArgumentException>(() => doc.Rename(id, " "));
        Assert.Throws<ArgumentException>(() => doc.EditProperty(id, p, x => x with { Name = doc.GetProperty(id, q).Name }));
        Assert.Same(snapshot, doc.Get(id));
        doc.SetType(id, p, true); Assert.False(doc.GetProperty(id, p).Value.AsBoolean());
        Assert.Throws<FormatException>(() => doc.SetValue(id, p, "1"));
        doc.SetType(id, p, false); Assert.Equal(0d, doc.GetProperty(id, p).Value.AsNumber());
    }
}