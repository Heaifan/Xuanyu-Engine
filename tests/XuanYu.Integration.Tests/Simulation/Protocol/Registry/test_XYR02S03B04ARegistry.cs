using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyr;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR02S03B04ARegistry
{
    [Fact]
    public void DiscoversRealModelsAndRunsWithoutManualRegistration()
    {
        using var temp = new TestAssetProject();
        var project = new ProjectContext();
        project.Create(temp.Root, "Project");
        var resources = project.Resources!;
        Guid first = CreateModel(resources, "First");
        Guid second = CreateModel(resources, "Second");
        var registry = resources.CreateXyrWorkflowRegistry();
        foreach (string id in new[] { "set", "if", "output", "math.abs" })
            Assert.Equal(id, registry.Get(id).Id);
        var instruction = registry.Get($"xyl.model:{first:D}");
        Assert.Equal("First", instruction.DisplayName);
        Assert.Equal("2.5", instruction.Parameters.Single(p => p.Id == "in.x").DefaultValue);
        Assert.Equal($"xyl.model:{second:D}", registry.Get($"xyl.model:{second:D}").Id);
        var draft = new XyrWorkflowDraft();
        draft.Insert(XyrWorkflowSlot.Root(0), instruction);
        var output = draft.Insert(XyrWorkflowSlot.Root(1), registry.Get("output"));
        draft.SetArguments(output.Id, new Dictionary<string, string> { ["name"] = "answer", ["value"] = "y" });
        Assert.Equal(7.5d, XyrWorkflowPreview.Run(draft, registry).Result.Outputs["answer"].AsNumber());
    }

    [Fact]
    public void RebuildDiscoversMovedAndUpdatedModelAndNewAsset()
    {
        using var temp = new TestAssetProject();
        var project = new ProjectContext();
        project.Create(temp.Root, "Project");
        var resources = project.Resources!;
        string path = resources.CreateXylMathModel("First", Definition());
        Guid id = resources.ReadIdentity(path)!.Value;
        var before = resources.CreateXyrWorkflowRegistry();
        resources.Move(path, resources.CreateDirectory(temp.Root, "Models"), "Renamed");
        resources.UpdateXylMathModel(id, XylMathModelJson.Deserialize("""
            {"name":"更新模型","inputs":{"x":4},"formulas":{"y":"x*3"},"outputs":["y"]}
            """));
        Guid added = CreateModel(resources, "Second");
        project.Close();
        project.Open(temp.Root);
        var after = project.Resources!.CreateXyrWorkflowRegistry();
        string instructionId = $"xyl.model:{id:D}";
        Assert.Equal("First", before.Get(instructionId).DisplayName);
        Assert.Equal("Renamed", after.Get(instructionId).DisplayName);
        Assert.Equal("4", after.Get(instructionId).Parameters.Single(p => p.Id == "in.x").DefaultValue);
        Assert.DoesNotContain(before.Instructions, i => i.Id == $"xyl.model:{added:D}");
        Assert.Equal($"xyl.model:{added:D}", after.Get($"xyl.model:{added:D}").Id);
    }

    [Fact]
    public void RegistryDoesNotLeakModelsAcrossProjects()
    {
        using var first = new TestAssetProject();
        using var second = new TestAssetProject();
        var project = new ProjectContext();
        project.Create(first.Root, "First");
        Guid oldId = CreateModel(project.Resources!, "Model");
        var before = project.Resources!.CreateXyrWorkflowRegistry();
        project.Close();
        project.Create(second.Root, "Second");
        Guid newId = CreateModel(project.Resources!, "Model");
        var after = project.Resources!.CreateXyrWorkflowRegistry();
        Assert.Equal($"xyl.model:{oldId:D}", before.Get($"xyl.model:{oldId:D}").Id);
        Assert.Equal($"xyl.model:{newId:D}", after.Get($"xyl.model:{newId:D}").Id);
        Assert.DoesNotContain(after.Instructions, i => i.Id == $"xyl.model:{oldId:D}");
    }

    private static Guid CreateModel(ProjectResources resources, string fileName) =>
        resources.ReadIdentity(resources.CreateXylMathModel(fileName, Definition()))!.Value;

    private static XylMathModelDefinition Definition() => XylMathModelJson.Deserialize("""
        {"name":"测试模型","inputs":{"x":2.5},"formulas":{"y":"x*3"},"outputs":["y"]}
        """);
}