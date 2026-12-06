using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL02AR02Errors
{
    [Fact]
    public void MissingReferencesFailWithoutFallingBackToDefaults()
    {
        var objects = new XylExperimentObjects();
        var property = new XylExperimentProperty(Guid.NewGuid(), "值", XylValue.FromNumber(5));
        var item = new XylExperimentObject(Guid.NewGuid(), "样本", [property]);
        objects.Add(item);
        XylParameterBinding[] bindings = [new("x", item.Id, property.Id)];
        objects.Replace(item with { Properties = [] });
        var missingProperty = Assert.Throws<XylModelException>(() =>
            XylExperimentBindings.Resolve(objects, bindings));
        Assert.Contains("实验属性不存在", missingProperty.Message);
        objects.Remove(item.Id);
        var missingObject = Assert.Throws<XylModelException>(() =>
            XylExperimentBindings.Resolve(objects, bindings));
        Assert.Contains("实验对象不存在", missingObject.Message);
    }

    [Fact]
    public void DuplicateParameterFailsAndSourceRemainsUnchanged()
    {
        var objects = new XylExperimentObjects();
        var property = new XylExperimentProperty(Guid.NewGuid(), "值", XylValue.FromNumber(5));
        var item = new XylExperimentObject(Guid.NewGuid(), "样本", [property]);
        objects.Add(item);
        var binding = new XylParameterBinding("x", item.Id, property.Id);
        var error = Assert.Throws<XylModelException>(() =>
            XylExperimentBindings.Resolve(objects, [binding, binding]));
        Assert.Contains("重复绑定", error.Message);
        Assert.Throws<XylModelException>(() => XylExperimentBindings.Resolve(objects,
            [binding with { ParameterName = " " }]));
        var valid = XylExperimentBindings.Resolve(objects, [binding]);
        Assert.Equal(5d, valid["x"].AsNumber());
        Assert.Equal(property, Assert.Single(objects.Get(item.Id).Properties));
    }

    [Fact]
    public void ModelOwnsParameterNameAndTypeValidation()
    {
        var objects = new XylExperimentObjects();
        var property = new XylExperimentProperty(Guid.NewGuid(), "开关", XylValue.FromBoolean(true));
        var item = new XylExperimentObject(Guid.NewGuid(), "样本", [property]);
        objects.Add(item);
        var model = XylCompiledModel.Compile(new("测试", [new("x", XylValue.FromNumber(1))],
            [new("y", "x+1")]));
        var unknown = XylExperimentBindings.Resolve(objects, [new("missing", item.Id, property.Id)]);
        var wrongType = XylExperimentBindings.Resolve(objects, [new("x", item.Id, property.Id)]);
        Assert.Contains("未定义模型参数", Assert.Throws<XylModelException>(() => model.Evaluate(unknown)).Message);
        Assert.Contains("模型参数类型不匹配", Assert.Throws<XylModelException>(() => model.Evaluate(wrongType)).Message);
        Assert.False(model.EvaluateTraced(wrongType).Succeeded);
        Assert.Equal(2d, model.Evaluate()["y"].AsNumber());
    }
}