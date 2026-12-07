using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL02CR01AComposition
{
    [Fact]
    public void ReusedModelExecutesInDependencyOrderAndKeepsDefaults()
    {
        Guid modelId = Guid.NewGuid(), first = Guid.NewGuid(), second = Guid.NewGuid();
        var multiply = XylCompiledModel.Compile(new("乘法", [new("x", Number(2)),
            new("factor", Number(3))], [new("y", "x*factor")]));
        var definition = new XylCompositeDefinition("两级变换", [new("input", Number(4))],
            [new(second, modelId, "第二级", [new("x", new(first, "y"))]),
             new(first, modelId, "第一级", [new("x", new(null, "input"))])],
            [new("result", new(second, "y")), new("intermediate", new(first, "y"))]);
        var composite = XylCompiledCompositeModel.Compile(definition, id => id == modelId ? multiply : null);
        var values = composite.Evaluate();
        Assert.Equal(36d, values["result"].AsNumber());
        Assert.Equal(12d, values["intermediate"].AsNumber());
        Assert.Equal(45d, composite.Evaluate(new Dictionary<string, XylValue>
            { ["input"] = Number(5) })["result"].AsNumber());
        Assert.Equal(6d, multiply.Evaluate()["y"].AsNumber());
        Assert.Equal(second, composite.Definition.Steps[0].Id);
    }

    [Fact]
    public void CompositeCanBeReferencedByAnotherCompositeAndReceiveObjectValues()
    {
        Guid baseId = Guid.NewGuid(), innerId = Guid.NewGuid();
        Guid innerStep = Guid.NewGuid(), outerStep = Guid.NewGuid();
        var baseModel = XylCompiledModel.Compile(new("翻倍", [new("x", Number(1))], [new("y", "x*2")]));
        var inner = XylCompiledCompositeModel.Compile(new("内层", [new("value", Number(2))],
            [new(innerStep, baseId, "翻倍", [new("x", new(null, "value"))])],
            [new("doubled", new(innerStep, "y"))]), id => id == baseId ? baseModel : null);
        var outer = XylCompiledCompositeModel.Compile(new("外层", [new("input", Number(3))],
            [new(outerStep, innerId, "引用复合模型", [new("value", new(null, "input"))])],
            [new("result", new(outerStep, "doubled"))]), id => id == innerId ? inner : null);
        var objects = new XylExperimentObjects();
        var property = new XylExperimentProperty(Guid.NewGuid(), "质量", Number(8));
        var item = new XylExperimentObject(Guid.NewGuid(), "样本", [property]);
        objects.Add(item);
        XylParameterBinding[] bindings = [new("input", item.Id, property.Id)];
        Assert.Equal(16d, outer.Evaluate(XylExperimentBindings.Resolve(objects, bindings))["result"].AsNumber());
        objects.Replace(item with { Properties = [property with { Value = Number(10) }] });
        Assert.Equal(20d, outer.Evaluate(XylExperimentBindings.Resolve(objects, bindings))["result"].AsNumber());
        Assert.Equal(6d, outer.Evaluate()["result"].AsNumber());
    }

    [Fact]
    public void CompileKeepsSnapshotAndBooleanOutputType()
    {
        Guid modelId = Guid.NewGuid(), stepId = Guid.NewGuid();
        var flag = XylValue.FromBoolean(true);
        var model = XylCompiledModel.Compile(new("布尔", [new("enabled", flag)],
            [new("active", "enabled", true)]));
        var bindings = new List<XylCompositeBinding> { new("enabled", new(null, "input")) };
        var steps = new List<XylCompositeStep> { new(stepId, modelId, "开关", bindings) };
        var outputs = new List<XylCompositeOutput> { new("result", new(stepId, "active")) };
        var composite = XylCompiledCompositeModel.Compile(new("组合", [new("input", flag)],
            steps, outputs), id => id == modelId ? model : null);
        bindings.Clear(); steps.Clear(); outputs.Clear();
        Assert.Single(composite.Definition.Steps);
        Assert.Single(composite.Definition.Steps[0].Bindings);
        Assert.True(composite.OutputPorts[0].IsBoolean);
        Assert.True(composite.Evaluate()["result"].AsBoolean());
        Assert.False(composite.Evaluate(new Dictionary<string, XylValue>
            { ["input"] = XylValue.FromBoolean(false) })["result"].AsBoolean());
    }

    private static XylValue Number(double value) => XylValue.FromNumber(value);
}