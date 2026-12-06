using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL02AR02Binding
{
    [Fact]
    public void MultipleObjectsFeedExistingModelAndTrace()
    {
        var objects = new XylExperimentObjects();
        var a = new XylExperimentObject(Guid.NewGuid(), "样本", [
            new(Guid.NewGuid(), "质量", XylValue.FromNumber(80)),
            new(Guid.NewGuid(), "速度", XylValue.FromNumber(5))]);
        var b = new XylExperimentObject(Guid.NewGuid(), "样本", [
            new(Guid.NewGuid(), "质量", XylValue.FromNumber(60)),
            new(Guid.NewGuid(), "速度", XylValue.FromNumber(3))]);
        objects.Add(a); objects.Add(b);
        var model = XylCompiledModel.Compile(new("能量", [
            new("m1", XylValue.FromNumber(0)), new("v1", XylValue.FromNumber(0)),
            new("m2", XylValue.FromNumber(0)), new("v2", XylValue.FromNumber(0)),
            new("k", XylValue.FromNumber(0.5))],
            [new("E", "k*(m1*v1^2+m2*v2^2)")]));
        XylParameterBinding[] bindings = [new("m1", a.Id, a.Properties[0].Id),
            new("v1", a.Id, a.Properties[1].Id), new("m2", b.Id, b.Properties[0].Id),
            new("v2", b.Id, b.Properties[1].Id)];
        var values = XylExperimentBindings.Resolve(objects, bindings);
        Assert.Equal(1270d, model.Evaluate(values)["E"].AsNumber());
        var trace = model.EvaluateTraced(values);
        Assert.True(trace.Succeeded);
        Assert.Equal(1270d, trace.Values["E"].AsNumber());
        Assert.Single(trace.Outputs);
        Assert.Equal(0d, model.Evaluate()["E"].AsNumber());
    }

    [Fact]
    public void RenameAndValueChangeKeepBindingIdentity()
    {
        var objects = new XylExperimentObjects();
        var property = new XylExperimentProperty(Guid.NewGuid(), "速度", XylValue.FromNumber(5));
        var item = new XylExperimentObject(Guid.NewGuid(), "甲", [property]);
        objects.Add(item);
        XylParameterBinding[] bindings = [new("x", item.Id, property.Id)];
        var model = XylCompiledModel.Compile(new("测试", [new("x", XylValue.FromNumber(0))],
            [new("y", "x*2")]));
        var first = XylExperimentBindings.Resolve(objects, bindings);
        objects.Replace(item with { Name = "乙", Properties = [property with
            { Name = "当前速度", Value = XylValue.FromNumber(8) }] });
        var second = XylExperimentBindings.Resolve(objects, bindings);
        Assert.Equal(10d, model.Evaluate(first)["y"].AsNumber());
        Assert.Equal(16d, model.Evaluate(second)["y"].AsNumber());
        Assert.Equal(8d, objects.Get(item.Id).Properties[0].Value.AsNumber());
    }

    [Fact]
    public void BooleanBindingAndUnboundDefault()
    {
        var objects = new XylExperimentObjects();
        var property = new XylExperimentProperty(Guid.NewGuid(), "开关", XylValue.FromBoolean(true));
        var item = new XylExperimentObject(Guid.NewGuid(), "样本", [property]);
        objects.Add(item);
        var model = XylCompiledModel.Compile(new("测试", [new("enabled", XylValue.FromBoolean(false)),
            new("x", XylValue.FromNumber(7))], [new("y", "if(enabled,x,0)")]));
        var bound = XylExperimentBindings.Resolve(objects, [new("enabled", item.Id, property.Id)]);
        Assert.Equal(7d, model.Evaluate(bound)["y"].AsNumber());
        Assert.Equal(0d, model.Evaluate(XylExperimentBindings.Resolve(objects, []))["y"].AsNumber());
    }
}