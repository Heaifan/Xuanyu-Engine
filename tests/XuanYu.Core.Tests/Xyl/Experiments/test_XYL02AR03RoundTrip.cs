using System.Text.Json;
using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL02AR03RoundTrip
{
    [Fact]
    public void CompleteExperimentRoundTripAndEvaluate()
    {
        var objects = new XylExperimentObjects();
        var a = new XylExperimentObject(Guid.NewGuid(), "对象", [
            new(Guid.NewGuid(), "质量", XylValue.FromNumber(80), "kg", "质量说明")], "甲说明");
        var b = new XylExperimentObject(Guid.NewGuid(), "对象", [
            new(Guid.NewGuid(), "启用", XylValue.FromBoolean(true))]);
        objects.Add(a); objects.Add(b);
        var model = XylCompiledModel.Compile(new("数学模型", [
            new("m", XylValue.FromNumber(0)), new("flag", XylValue.FromBoolean(false)),
            new("v", XylValue.FromNumber(5))], [new("E", "if(flag, 0.5*m*v^2, 0)", Unit: "J")]));
        XylParameterBinding[] bindings = [new("m", a.Id, a.Properties[0].Id),
            new("flag", b.Id, b.Properties[0].Id)];
        var experiment = new XylExperimentDocument("实验", objects, model, bindings, "实验说明");
        string json = XylExperimentJson.Serialize(experiment);
        var restored = XylExperimentJson.Deserialize(json);
        Assert.Equal(experiment.Name, restored.Name);
        Assert.Equal(experiment.Description, restored.Description);
        Assert.Equal(a.Description, restored.Objects.Get(a.Id).Description);
        Assert.Equal(a.Properties.ToArray(), restored.Objects.Get(a.Id).Properties.ToArray());
        Assert.Equal(b.Properties.ToArray(), restored.Objects.Get(b.Id).Properties.ToArray());
        Assert.Equal(bindings, restored.Bindings.ToArray());
        Assert.Equal(XylModelJson.Serialize(model), XylModelJson.Serialize(restored.Model));
        Assert.Equal(1000d, restored.Evaluate()["E"].AsNumber());
        Assert.Equal(json, XylExperimentJson.Serialize(restored));
        var trace = restored.EvaluateTraced();
        Assert.True(trace.Succeeded);
        Assert.Equal(1000d, trace.Values["E"].AsNumber());
        restored.Objects.Replace(a with { Name = "改名", Properties = [
            a.Properties[0] with { Value = XylValue.FromNumber(40) }] });
        Assert.Equal(500d, restored.Evaluate()["E"].AsNumber());
        Assert.Equal(1000d, experiment.Evaluate()["E"].AsNumber());
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.Equal(JsonValueKind.Object, root.GetProperty("model").ValueKind);
        var rows = root.GetProperty("objects");
        Assert.Equal(JsonValueKind.Number, rows[0].GetProperty("properties")[0].GetProperty("value").ValueKind);
        Assert.Equal(JsonValueKind.True, rows[1].GetProperty("properties")[0].GetProperty("value").ValueKind);
    }

    [Fact]
    public void ConstantExperimentWithNoObjectsOrBindings()
    {
        var model = XylCompiledModel.Compile(new("常量", [], [new("y", "2+3")]));
        var original = new XylExperimentDocument("空实验", new(), model, []);
        var restored = XylExperimentJson.Deserialize(XylExperimentJson.Serialize(original));
        Assert.Empty(restored.Objects.Objects);
        Assert.Empty(restored.Bindings);
        Assert.Equal(5d, restored.Evaluate()["y"].AsNumber());
    }

    [Fact]
    public void IncompleteBindingCanBeSavedButCannotExecute()
    {
        var model = XylCompiledModel.Compile(new("模型", [new("x", XylValue.FromNumber(0))], [new("y", "x")]));
        var original = new XylExperimentDocument("待修复", new(), model,
            [new("x", Guid.NewGuid(), Guid.NewGuid())]);
        var restored = XylExperimentJson.Deserialize(XylExperimentJson.Serialize(original));
        Assert.Equal(original.Bindings.ToArray(), restored.Bindings.ToArray());
        Assert.Throws<XylModelException>(() => restored.Evaluate());
    }

    [Fact]
    public void LoadingDoesNotRunFormula()
    {
        var model = XylCompiledModel.Compile(new("待实验", [new("x", XylValue.FromNumber(0))], [new("y", "1/x")]));
        var original = new XylExperimentDocument("待运行", new(), model, []);
        var restored = XylExperimentJson.Deserialize(XylExperimentJson.Serialize(original));
        Assert.False(restored.EvaluateTraced().Succeeded);
    }
}