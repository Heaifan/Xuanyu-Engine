using System.Text.Json;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR02S03B02ModelBindings
{
    [Fact]
    public void MatchingInputsKeepDefaultsAndExecuteRealModel()
    {
        using var temp = new TestAssetProject();
        var project = new ProjectContext();
        project.Create(temp.Root, "Project");
        var registry = CreateRegistry(project.Resources!, out var instruction);
        var draft = new XyrWorkflowDraft();
        Set(draft, registry, XyrWorkflowSlot.Root(0), "x", "4");
        Set(draft, registry, XyrWorkflowSlot.Root(1), "enabled", "false");
        var model = draft.InsertWithMatchingInputs(XyrWorkflowSlot.Root(2), instruction, registry);
        Assert.Equal("x", model.Arguments["in.x"]);
        Assert.Equal("enabled", model.Arguments["in.enabled"]);
        Assert.Equal("3", model.Arguments["in.factor"]);
        draft.Undo(); Assert.Equal(2, draft.Steps.Count);
        draft.Redo(); Assert.Equal(model.Arguments["in.x"], draft.Find(model.Id).Step.Arguments["in.x"]);
        var output = draft.Insert(XyrWorkflowSlot.Root(3), registry.Get("output"));
        draft.SetArguments(output.Id, new Dictionary<string, string> { ["name"] = "result", ["value"] = "y" });
        Assert.Equal(new[] { "enabled", "ok", "x", "y" }, draft.AvailableVariables(output.Id, registry));
        Assert.Equal(new[] { "enabled", "ok", "x", "y" }, draft.AssignedNames(instruction.Id, registry));
        var trace = new XyrWorkflowTrace();
        var result = XyrWorkflowPreview.Run(draft, registry, trace);
        Assert.Equal(12d, result.Result.Outputs["result"].AsNumber());
        Assert.False(Assert.Single(trace.Entries, item => item.StepId == model.Id).VariablesAfter["ok"].AsBoolean());
    }

    [Fact]
    public void ConditionalOutputsOnlyBecomeAvailableOnBothPaths()
    {
        using var temp = new TestAssetProject();
        var project = new ProjectContext();
        project.Create(temp.Root, "Project");
        var registry = CreateRegistry(project.Resources!, out var instruction);
        var draft = new XyrWorkflowDraft();
        var branch = draft.Insert(XyrWorkflowSlot.Root(0), registry.Get("if"));
        Set(draft, registry, new(branch.Id, false, 0), "x", "9");
        var yes = draft.InsertWithMatchingInputs(new(branch.Id, false, 1), instruction, registry);
        Assert.Equal("x", yes.Arguments["in.x"]);
        var after = draft.InsertWithMatchingInputs(XyrWorkflowSlot.Root(1), instruction, registry);
        Assert.Equal("2", after.Arguments["in.x"]);
        Assert.Empty(draft.AvailableVariables(after.Id, registry));
        var no = draft.InsertWithMatchingInputs(new(branch.Id, true, 0), instruction, registry);
        Assert.Equal("2", no.Arguments["in.x"]);
        Assert.Equal(new[] { "ok", "y" }, draft.AvailableVariables(after.Id, registry));
    }

    [Fact]
    public void CatalogDescribesInputAndOutputRolesWithoutChangingPlainInsertion()
    {
        using var temp = new TestAssetProject();
        var project = new ProjectContext();
        project.Create(temp.Root, "Project");
        var registry = CreateRegistry(project.Resources!, out var instruction);
        using var json = JsonDocument.Parse(XyrInstructionCatalog.Describe(registry));
        var item = json.RootElement.GetProperty("instructions").EnumerateArray()
            .Single(i => i.GetProperty("id").GetString() == instruction.Id);
        Assert.True(item.GetProperty("writesVariable").GetBoolean());
        var parameters = item.GetProperty("parameters").EnumerateArray().ToDictionary(p => p.GetProperty("id").GetString()!);
        Assert.True(parameters["out.y"].GetProperty("variableTarget").GetBoolean());
        Assert.False(parameters["in.x"].GetProperty("variableTarget").GetBoolean());
        Assert.Equal("x", parameters["in.x"].GetProperty("matchingInputName").GetString());
        var draft = new XyrWorkflowDraft();
        Set(draft, registry, XyrWorkflowSlot.Root(0), "x", "9");
        Assert.Equal("2", draft.Insert(XyrWorkflowSlot.Root(1), instruction).Arguments["in.x"]);
    }

    private static XyrWorkflowRegistry CreateRegistry(ProjectResources resources, out XyrWorkflowInstruction instruction)
    {
        string path = resources.CreateXylMathModel("Model", XylMathModelJson.Deserialize("""
            {"name":"绑定测试","inputs":{"x":2,"factor":3,"enabled":true},
             "formulas":{"y":"x*factor","ok":{"expression":"enabled","type":"boolean"}},"outputs":["y","ok"]}
            """));
        instruction = resources.CreateXyrModelInstruction(resources.ReadIdentity(path)!.Value);
        var registry = XyrWorkflowRegistry.CreateDefault(); registry.Register(instruction); return registry;
    }

    private static void Set(XyrWorkflowDraft draft, XyrWorkflowRegistry registry, XyrWorkflowSlot slot,
        string name, string value)
    {
        var step = draft.Insert(slot, registry.Get("set"));
        draft.SetArguments(step.Id, new Dictionary<string, string> { ["name"] = name, ["value"] = value });
    }
}