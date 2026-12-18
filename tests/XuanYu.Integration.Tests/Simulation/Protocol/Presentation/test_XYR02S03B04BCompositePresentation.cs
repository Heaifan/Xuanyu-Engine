using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR02S03B04BCompositePresentation
{
    [Fact]
    public void LegacyAndCompositeShowTheirActualDefinitions()
    {
        using var temp = new TestAssetProject();
        var project = new ProjectContext(); project.Create(temp.Root, "Project");
        var resources = project.Resources!;
        var legacy = new XylModelDefinition("子模型", [new("x", XylValue.FromNumber(2))], [new("y", "x*2")]);
        string path = resources.CreateXylModel("Child", legacy);
        Guid childId = resources.ReadIdentity(path)!.Value;
        Guid childStep = Guid.NewGuid(), inlineStep = Guid.NewGuid();
        var formula = XylInlineFormula.Create("自由公式", new("z", "p+1"));
        var definition = new XylCompositeDefinition("组合模型", [new("x", XylValue.FromNumber(2))],
            [new(childStep, childId, "调用子模型", [new("x", new(Name: "x", StepId: null))]),
             new(inlineStep, Guid.Empty, "内联计算", [new("p", new(Name: "y", StepId: childStep))]) { InlineFormula = formula }],
            [new("result", new(Name: "z", StepId: inlineStep))]);
        string compositePath = resources.CreateXylCompositeModel("Composite", definition);
        Guid id = resources.ReadIdentity(compositePath)!.Value;
        var registry = resources.CreateXyrWorkflowRegistry();
        Assert.Equal("y = x*2", registry.Get($"xyl.model:{childId:D}").ModelInfo!.FormulaSummary);
        var info = registry.Get($"xyl.model:{id:D}").ModelInfo!;
        Assert.Equal("组合模型", info.Kind);
        Assert.Contains("内联计算 / z = p+1", info.Formulas);
        Assert.Contains($"调用子模型 → 模型 {childId:D}", info.References);
        Assert.Contains("内联计算.p ← 调用子模型.y", info.References);
        Assert.Contains("输出 result ← 内联计算.z", info.References);
        Assert.Equal(5d, resources.LoadXylModel(id).Evaluate()["result"].AsNumber());
    }
}