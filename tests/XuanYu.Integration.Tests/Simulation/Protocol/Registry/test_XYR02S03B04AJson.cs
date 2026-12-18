using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR02S03B04AJson
{
    [Fact]
    public void RealWorkflowRoundTripsAfterModelMoveAndProjectReopen()
    {
        using var temp = new TestAssetProject();
        var project = new ProjectContext();
        project.Create(temp.Root, "Project");
        var resources = project.Resources!;
        string modelPath = CreateModel(resources, "Model");
        Guid id = resources.ReadIdentity(modelPath)!.Value;
        var registry = resources.CreateXyrWorkflowRegistry();
        var draft = CreateDraft(registry, id);
        string source = XyrWorkflowJson.Serialize(draft.Steps, registry);
        Assert.Equal(source, XyrWorkflowJson.Serialize(XyrWorkflowJson.Deserialize(source, registry), registry));
        string path = resources.CreateXyrWorkflow("Mechanism", draft.Steps);
        Guid workflowId = resources.ReadIdentity(path)!.Value;
        resources.Move(modelPath, resources.CreateDirectory(temp.Root, "Models"), "Renamed");
        project.Close();
        project.Open(temp.Root);
        resources = project.Resources!;
        var opened = resources.OpenXyrWorkflow(path);
        Assert.Equal(workflowId, opened.AssetId);
        Assert.Equal(source, XyrWorkflowJson.SerializeDraft(opened.Steps));
        registry = resources.CreateXyrWorkflowRegistry();
        var changed = CreateDraft(registry, id, "4");
        resources.UpdateXyrWorkflow(workflowId, changed.Steps);
        var loaded = resources.OpenXyrWorkflow(path);
        Assert.Equal(workflowId, loaded.AssetId);
        Assert.Equal(XyrWorkflowJson.SerializeDraft(changed.Steps), XyrWorkflowJson.SerializeDraft(loaded.Steps));
        Assert.Equal("4", loaded.Steps[0].Arguments["in.x"]);
    }

    [Fact]
    public void UnrelatedInvalidModelDoesNotBlockAssetRoundTrip()
    {
        using var temp = new TestAssetProject();
        var project = new ProjectContext();
        project.Create(temp.Root, "Project");
        var resources = project.Resources!;
        Guid id = resources.ReadIdentity(CreateModel(resources, "Good"))!.Value;
        var registry = resources.CreateXyrWorkflowRegistry();
        var draft = new XyrWorkflowDraft();
        var branch = draft.Insert(XyrWorkflowSlot.Root(0), registry.Get("if"));
        var instruction = registry.Get($"xyl.model:{id:D}");
        draft.Insert(new XyrWorkflowSlot(branch.Id, false, 0), instruction);
        draft.Insert(new XyrWorkflowSlot(branch.Id, true, 0), instruction);
        File.WriteAllText(CreateModel(resources, "Broken"), "{");
        string path = resources.CreateXyrWorkflow("Mechanism", draft.Steps);
        var opened = resources.OpenXyrWorkflow(path);
        Assert.Equal(XyrWorkflowJson.SerializeDraft(draft.Steps), XyrWorkflowJson.SerializeDraft(opened.Steps));
        resources.UpdateXyrWorkflow(opened.AssetId, draft.Steps);
        Assert.Empty(resources.OpenXyrWorkflow(resources.CreateXyrWorkflow("Empty", [])).Steps);
    }

    [Fact]
    public void MissingReferencedModelRejectsOpeningMechanism()
    {
        using var temp = new TestAssetProject();
        var project = new ProjectContext();
        project.Create(temp.Root, "Project");
        var resources = project.Resources!;
        string modelPath = CreateModel(resources, "Model");
        Guid id = resources.ReadIdentity(modelPath)!.Value;
        var draft = CreateDraft(resources.CreateXyrWorkflowRegistry(), id);
        string path = resources.CreateXyrWorkflow("Mechanism", draft.Steps);
        // 模拟工程外部删除，不依赖尚未验证的 XYA 引用保护行为。
        File.Delete(modelPath);
        Assert.Throws<XylModelException>(() => resources.OpenXyrWorkflow(path));
    }

    private static string CreateModel(ProjectResources resources, string name) =>
        resources.CreateXylMathModel(name, XylMathModelJson.Deserialize("""
            {"name":"测试模型","inputs":{"x":2.5},"formulas":{"y":"x*3"},"outputs":["y"]}
            """));

    private static XyrWorkflowDraft CreateDraft(XyrWorkflowRegistry registry, Guid id, string input = "2.5")
    {
        var draft = new XyrWorkflowDraft();
        var model = draft.Insert(XyrWorkflowSlot.Root(0), registry.Get($"xyl.model:{id:D}"));
        draft.SetArguments(model.Id, new Dictionary<string, string>(model.Arguments) { ["in.x"] = input });
        var output = draft.Insert(XyrWorkflowSlot.Root(1), registry.Get("output"));
        draft.SetArguments(output.Id, new Dictionary<string, string> { ["name"] = "answer", ["value"] = "y" });
        return draft;
    }
}