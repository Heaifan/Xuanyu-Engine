using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR02S03B04BPresentation
{
    [Fact]
    public void RealAssetProvidesOriginalFormulasAndTypedPorts()
    {
        using var temp = new TestAssetProject();
        var project = new ProjectContext(); project.Create(temp.Root, "Project");
        var resources = project.Resources!;
        string path = resources.CreateXylMathModel("Model", XylMathModelJson.Deserialize("""
            {"name":"展示模型","inputs":{"x":{"value":2.5,"unit":"m"},"enabled":true},
             "formulas":{"y":"x*3","ok":{"expression":"enabled","type":"boolean"}},"outputs":["y","ok"]}
            """));
        Guid id = resources.ReadIdentity(path)!.Value;
        var registry = resources.CreateXyrWorkflowRegistry();
        var instruction = registry.Get($"xyl.model:{id:D}");
        var info = Assert.IsType<XyrModelPresentation>(instruction.ModelInfo);
        Assert.Equal(id, info.AssetId);
        Assert.Equal(Path.GetRelativePath(temp.Root, path), info.AssetPath);
        Assert.Contains("y = x*3", info.Formulas);
        Assert.Contains("ok = enabled", info.Formulas);
        Assert.Equal(2, info.Formulas.Count);
        Assert.Equal("m", info.Inputs.Single(p => p.Name == "x").Unit);
        Assert.Equal(2.5d, info.Inputs.Single(p => p.Name == "x").DefaultValue.AsNumber());
        Assert.True(info.Outputs.Single(p => p.Name == "ok").IsBoolean);
        Assert.Null(registry.Get("set").ModelInfo);
        Assert.Equal(info.AssetPath, resources.CreateXyrModelInstruction(id).ModelInfo!.AssetPath);
    }

    [Fact]
    public void BindingEditsDoNotChangeFormulaAndRefreshUsesNewDefinition()
    {
        using var temp = new TestAssetProject();
        var project = new ProjectContext(); project.Create(temp.Root, "Project");
        var resources = project.Resources!;
        string path = resources.CreateXylMathModel("Model", Model("x*3"));
        Guid id = resources.ReadIdentity(path)!.Value;
        var registry = resources.CreateXyrWorkflowRegistry();
        var instruction = registry.Get($"xyl.model:{id:D}");
        var draft = new XyrWorkflowDraft { Registry = registry };
        var set = draft.Insert(XyrWorkflowSlot.Root(0), registry.Get("set"));
        draft.SetArguments(set.Id, new Dictionary<string, string> { ["name"] = "x", ["value"] = "5" });
        var model = draft.InsertWithMatchingInputs(XyrWorkflowSlot.Root(1), instruction, registry);
        Assert.Equal("x", model.Arguments["in.x"]);
        draft.SetDetails(model.Id, new Dictionary<string, string> { ["in.x"] = "x*3", ["out.y"] = "result" }, "绑定测试");
        var output = draft.Insert(XyrWorkflowSlot.Root(2), registry.Get("output"));
        draft.SetArguments(output.Id, new Dictionary<string, string> { ["name"] = "answer", ["value"] = "result" });
        Assert.Equal("y = x*3", instruction.ModelInfo!.FormulaSummary);
        string json = XyrWorkflowJson.SerializeDraft(draft.Steps);
        Assert.DoesNotContain("formulaSummary", json);
        draft.ApplySource(json.Replace("\"value\": \"5\"", "\"value\": \"4\"", StringComparison.Ordinal));
        Assert.Equal(36d, XyrWorkflowPreview.Run(draft, registry).Result.Outputs["answer"].AsNumber());
        draft.Undo();
        Assert.Equal(45d, XyrWorkflowPreview.Run(draft, registry, new XyrWorkflowTrace()).Result.Outputs["answer"].AsNumber());
        Assert.Equal(45d, XyrWorkflowPreview.Run(draft, registry).Result.Outputs["answer"].AsNumber());
        string workflow = resources.CreateXyrWorkflow("Rule", draft.Steps);
        resources.UpdateXylMathModel(id, Model("x*4"));
        var refreshed = resources.CreateXyrWorkflowRegistry();
        Assert.True(draft.CanUseRegistry(refreshed));
        draft.Registry = refreshed;
        draft.Load(resources.OpenXyrWorkflow(workflow).Steps);
        Assert.Equal("y = x*4", refreshed.Get(instruction.Id).ModelInfo!.FormulaSummary);
        Assert.Equal(60d, XyrWorkflowPreview.Run(draft, refreshed).Result.Outputs["answer"].AsNumber());
        Assert.Equal("y = x*3", instruction.ModelInfo.FormulaSummary);
    }

    private static XylMathModelDefinition Model(string formula) => new("展示模型",
        [new("x", XylValue.FromNumber(2.5))], [new("y", formula)], ["y"], new Dictionary<string, Guid>());
}