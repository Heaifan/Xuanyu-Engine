using System.Text.Json;
using System.Text.Json.Nodes;
using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL02CR02C03B02AFormula
{
    [Fact]
    public void AstDerivesPortsAndRetainsTypedDefaults()
    {
        var formula = XylInlineFormula.Create("公式", new("y", "if(flag,x*x+2,0)"),
            [new("x", XylValue.FromNumber(3), "m"), new("flag", XylValue.FromBoolean(true))]);
        var model = XylInlineFormula.Compile(formula);
        Assert.Equal(new[] { "flag", "x" }, model.Parameters.Select(p => p.Name));
        Assert.Equal("m", model.Parameters[1].Unit);
        Assert.True(model.Parameters[0].DefaultValue.AsBoolean());
        Assert.Equal(11d, model.Evaluate()["y"].AsNumber());
        var updated = XylInlineFormula.Create("公式", new("y", "x+z"), formula.Parameters);
        Assert.Equal(new[] { "x", "z" }, updated.Parameters.Select(p => p.Name));
        Assert.Equal(3d, XylInlineFormula.Compile(updated).Evaluate()["y"].AsNumber());
    }

    [Fact]
    public void InlineRoundTripAndTraceNeverResolveAnAsset()
    {
        var step = new XylCompositeStep(Guid.NewGuid(), Guid.Empty, "自由公式", [])
        { InlineFormula = XylInlineFormula.Create("自由公式", new("y", "x*2"), [new("x", XylValue.FromNumber(3))]) };
        var definition = new XylCompositeDefinition("组合", [], [step], [new("result", new(step.Id, "y"))]);
        string json = XylCompositeJson.Serialize(definition);
        Assert.DoesNotContain("modelId", json);
        Assert.Contains("0.2.0", json);
        var restored = XylCompositeJson.Deserialize(json, _ => throw new InvalidOperationException("不得读取资产"));
        Assert.Equal(json, XylCompositeJson.Serialize(restored));
        var trace = restored.EvaluateTraced();
        Assert.True(trace.Succeeded);
        Assert.Equal(6d, trace.Values["result"].AsNumber());
        var node = Assert.Single(trace.Steps);
        Assert.True(node.IsInlineFormula);
        Assert.Equal(step.Id, node.StepId);
        Assert.Equal(6d, node.FormulaTrace!.Values["y"].AsNumber());
    }

    [Fact]
    public void RejectsInvalidInlineContractAndAmbiguousJson()
    {
        var formula = XylInlineFormula.Create("公式", new("y", "x*2"));
        Assert.Throws<XylModelException>(() => XylInlineFormula.Compile(formula with { Parameters = [] }));
        Assert.Throws<XylModelException>(() => XylInlineFormula.Compile(formula with { Outputs = [..formula.Outputs, new("z", "1")] }));
        var step = new XylCompositeStep(Guid.NewGuid(), Guid.Empty, "公式", []) { InlineFormula = formula };
        var definition = new XylCompositeDefinition("组合", [], [step], []);
        var root = JsonNode.Parse(XylCompositeJson.Serialize(definition))!.AsObject();
        var item = root["steps"]![0]!.AsObject();
        item["modelId"] = Guid.NewGuid().ToString();
        Assert.Throws<JsonException>(() => XylCompositeJson.DeserializeDefinition(root.ToJsonString()));
        item.Remove("modelId"); root["version"] = "0.1.0";
        Assert.Throws<JsonException>(() => XylCompositeJson.DeserializeDefinition(root.ToJsonString()));
        root["version"] = "0.2.0"; item.Remove("inlineFormula");
        Assert.Throws<JsonException>(() => XylCompositeJson.DeserializeDefinition(root.ToJsonString()));
        Assert.Throws<XylModelException>(() => XylCompositeJson.Serialize(definition with
        { Steps = [step with { ModelId = Guid.NewGuid() }] }));
    }
}