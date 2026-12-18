using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR02S03B04AEditing
{
    [Fact]
    public void ProjectDraftUsesModelInputsOutputsAndJsonWithUndo()
    {
        using var temp = new TestAssetProject();
        var project = new ProjectContext();
        project.Create(temp.Root, "Project");
        var resources = project.Resources!;
        Guid modelId = resources.ReadIdentity(CreateModel(resources, "Model"))!.Value;
        var registry = resources.CreateXyrWorkflowRegistry();
        var draft = new XyrWorkflowDraft { Registry = registry };
        var set = draft.Insert(XyrWorkflowSlot.Root(0), registry.Get("set"));
        draft.SetArguments(set.Id, new Dictionary<string, string> { ["name"] = "x", ["value"] = "4" });
        var model = draft.InsertWithMatchingInputs(XyrWorkflowSlot.Root(1), registry.Get($"xyl.model:{modelId:D}"), registry);
        Assert.Equal("x", model.Arguments["in.x"]);
        var output = draft.Insert(XyrWorkflowSlot.Root(2), registry.Get("output"));
        draft.SetArguments(output.Id, new Dictionary<string, string> { ["name"] = "answer", ["value"] = "y" });
        Assert.Contains("y", draft.AvailableVariables(output.Id));
        Assert.Contains("y", draft.AssignedNames("set"));
        string source = XyrWorkflowJson.SerializeDraft(draft.Steps);
        draft.ApplySource(source.Replace("\"value\": \"4\"", "\"value\": \"5\"", StringComparison.Ordinal));
        Assert.Equal(15d, XyrWorkflowPreview.Run(draft, registry).Result.Outputs["answer"].AsNumber());
        draft.Undo();
        Assert.Equal(12d, XyrWorkflowPreview.Run(draft, registry).Result.Outputs["answer"].AsNumber());
        draft.Redo();
        Assert.Equal(15d, XyrWorkflowPreview.Run(draft, registry).Result.Outputs["answer"].AsNumber());
        string accepted = XyrWorkflowJson.SerializeDraft(draft.Steps);
        Assert.ThrowsAny<Exception>(() => draft.ApplySource("{"));
        Assert.Equal(accepted, XyrWorkflowJson.SerializeDraft(draft.Steps));
        string path = resources.CreateXyrWorkflow("Mechanism", draft.Steps);
        draft.Load(resources.OpenXyrWorkflow(path).Steps);
        Assert.Equal(15d, XyrWorkflowPreview.Run(draft, registry).Result.Outputs["answer"].AsNumber());
    }

    [Fact]
    public void InvalidModelIsReportedWithoutHidingValidModel()
    {
        using var temp = new TestAssetProject();
        var project = new ProjectContext();
        project.Create(temp.Root, "Project");
        var resources = project.Resources!;
        Guid id = resources.ReadIdentity(CreateModel(resources, "Good"))!.Value;
        string broken = CreateModel(resources, "Broken");
        File.WriteAllText(broken, "{");
        var errors = new List<string>();
        var registry = resources.CreateXyrWorkflowRegistry(errors.Add);
        Assert.Contains(broken, Assert.Single(errors));
        Assert.Equal($"xyl.model:{id:D}", registry.Get($"xyl.model:{id:D}").Id);
        Assert.Equal("set", registry.Get("set").Id);
    }

    [Fact]
    public void RefreshPreservesDraftAndUndoHistoryWhenModelDisappears()
    {
        using var temp = new TestAssetProject();
        var project = new ProjectContext();
        project.Create(temp.Root, "Project");
        var resources = project.Resources!;
        string path = CreateModel(resources, "Model");
        Guid id = resources.ReadIdentity(path)!.Value;
        var registry = resources.CreateXyrWorkflowRegistry();
        var draft = new XyrWorkflowDraft { Registry = registry };
        var model = draft.Insert(XyrWorkflowSlot.Root(0), registry.Get($"xyl.model:{id:D}"));
        File.Delete(path);
        var updated = resources.CreateXyrWorkflowRegistry();
        Assert.False(draft.CanUseRegistry(updated));
        draft.Delete(model.Id);
        Assert.False(draft.CanUseRegistry(updated));
        draft.Undo();
        Assert.Equal(model.Id, Assert.Single(draft.Steps).Id);
        draft.Load([]);
        Assert.True(draft.CanUseRegistry(updated));
    }

    private static string CreateModel(ProjectResources resources, string name) =>
        resources.CreateXylMathModel(name, XylMathModelJson.Deserialize("""
            {"name":"测试模型","inputs":{"x":2.5},"formulas":{"y":"x*3"},"outputs":["y"]}
            """));
}