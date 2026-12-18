using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL02AR01Objects
{
    [Fact]
    public void CreateEditRemoveAndPreserveIdentity()
    {
        var objects = new XylExperimentObjects();
        var id = Guid.NewGuid();
        var property = new XylExperimentProperty(Guid.NewGuid(), "速度", XylValue.FromNumber(5), "m/s", "测试值");
        objects.Add(new(id, "实验甲", [property]));
        var original = objects.Get(id);
        var changed = property with { Name = "当前速度", Value = XylValue.FromNumber(8) };
        var flag = new XylExperimentProperty(Guid.NewGuid(), "启用", XylValue.FromBoolean(true));
        objects.Replace(original with { Name = "实验乙", Properties = [changed, flag] });
        var current = objects.Get(id);
        Assert.Equal(id, current.Id);
        Assert.Equal("实验乙", current.Name);
        Assert.Equal(property.Id, current.Properties[0].Id);
        Assert.Equal("当前速度", current.Properties[0].Name);
        Assert.Equal(8d, current.Properties[0].Value.AsNumber());
        Assert.Equal("m/s", current.Properties[0].Unit);
        Assert.Equal("测试值", current.Properties[0].Description);
        Assert.True(current.Properties[1].Value.AsBoolean());
        Assert.Equal(5d, original.Properties[0].Value.AsNumber());
        objects.Replace(current with { Properties = [flag] });
        Assert.Equal(flag, Assert.Single(objects.Get(id).Properties));
        Assert.True(objects.Remove(id));
        Assert.Empty(objects.Objects);
        Assert.False(objects.Remove(id));
        Assert.Throws<KeyNotFoundException>(() => objects.Get(id));
    }

    [Fact]
    public void ObjectsWithSameDisplayNameRemainIndependent()
    {
        var objects = new XylExperimentObjects();
        var first = new XylExperimentObject(Guid.NewGuid(), "样本", []);
        var second = first with { Id = Guid.NewGuid() };
        objects.Add(first);
        objects.Add(second);
        objects.Replace(first with { Name = "甲" });
        Assert.Equal("样本", objects.Get(second.Id).Name);
        Assert.Equal(2, objects.Objects.Count);
        Assert.Throws<InvalidOperationException>(() => objects.Add(first));
        Assert.Throws<KeyNotFoundException>(() => objects.Replace(first with { Id = Guid.NewGuid() }));
    }

    [Fact]
    public void SnapshotDoesNotExposeMutablePropertyList()
    {
        var objects = new XylExperimentObjects();
        var property = new XylExperimentProperty(Guid.NewGuid(), "x", XylValue.FromNumber(1));
        var properties = new List<XylExperimentProperty> { property };
        var definition = new XylExperimentObject(Guid.NewGuid(), "样本", properties);
        objects.Add(definition);
        properties.Clear();
        Assert.Equal(property, Assert.Single(objects.Get(definition.Id).Properties));
    }

    [Fact]
    public void InvalidReplacementKeepsAcceptedDefinition()
    {
        var objects = new XylExperimentObjects();
        var property = new XylExperimentProperty(Guid.NewGuid(), "x", XylValue.FromNumber(1));
        var definition = new XylExperimentObject(Guid.NewGuid(), "样本", [property]);
        objects.Add(definition);
        var original = objects.Get(definition.Id);
        Assert.Throws<ArgumentException>(() => objects.Replace(definition with
            { Properties = [property, property with { Id = Guid.NewGuid() }] }));
        Assert.Throws<ArgumentException>(() => objects.Replace(definition with
            { Properties = [property, property with { Name = "y" }] }));
        Assert.Throws<ArgumentException>(() => objects.Replace(definition with { Name = " " }));
        Assert.Throws<ArgumentException>(() => objects.Add(definition with { Id = Guid.Empty }));
        Assert.Throws<ArgumentException>(() => objects.Replace(definition with
            { Properties = [property with { Id = Guid.Empty }] }));
        Assert.Same(original, objects.Get(definition.Id));
        Assert.Single(objects.Objects);
    }
}