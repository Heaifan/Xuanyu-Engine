using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR02S03B04AReferences
{
    [Fact]
    public void NestedWorkflowReferencesProtectModelAfterMoveUntilUnlinked()
    {
        using var temp = new TestAssetProject();
        var project = new ProjectContext();
        project.Create(temp.Root, "Project");
        var resources = project.Resources!;
        string model = CreateModel(resources);
        Guid id = resources.ReadIdentity(model)!.Value;
        var registry = resources.CreateXyrWorkflowRegistry();
        var draft = new XyrWorkflowDraft();
        var branch = draft.Insert(XyrWorkflowSlot.Root(0), registry.Get("if"));
        var instruction = registry.Get($"xyl.model:{id:D}");
        draft.Insert(new XyrWorkflowSlot(branch.Id, false, 0), instruction);
        draft.Insert(new XyrWorkflowSlot(branch.Id, true, 0), instruction);
        string workflow = resources.CreateXyrWorkflow("Mechanism", draft.Steps);
        var link = Assert.Single(resources.InspectReferences().References,
            r => r.SourcePath == workflow && r.TargetId == id);
        Assert.Equal(model, link.TargetPath);
        Assert.Throws<InvalidOperationException>(() => resources.DeleteMany([model]));
        string folder = resources.CreateDirectory(temp.Root, "Models");
        resources.Move(model, folder, "Renamed");
        string moved = resources.InspectReferences().Find(id)!;
        Assert.NotEqual(model, moved);
        Assert.Equal(moved, Assert.Single(resources.InspectReferences().References,
            r => r.SourcePath == workflow && r.TargetId == id).TargetPath);
        Assert.Throws<InvalidOperationException>(() => resources.DeleteMany([moved]));
        resources.UpdateXyrWorkflow(resources.ReadIdentity(workflow)!.Value, []);
        resources.DeleteMany([moved]);
        Assert.False(File.Exists(moved));
        Assert.True(File.Exists(workflow));
    }

    [Fact]
    public void DeletingWorkflowTogetherWithItsModelIsAllowed()
    {
        using var temp = new TestAssetProject();
        var project = new ProjectContext();
        project.Create(temp.Root, "Project");
        var resources = project.Resources!;
        string model = CreateModel(resources);
        var draft = new XyrWorkflowDraft();
        draft.Insert(XyrWorkflowSlot.Root(0), resources.CreateXyrModelInstruction(resources.ReadIdentity(model)!.Value));
        string workflow = resources.CreateXyrWorkflow("Mechanism", draft.Steps);
        resources.DeleteMany([model, workflow]);
        Assert.False(File.Exists(model));
        Assert.False(File.Exists(workflow));
    }

    [Fact]
    public void ReferenceReportDiagnosesWrongTypeAndMissingModelWithoutLoadingModel()
    {
        using var temp = new TestAssetProject();
        var project = new ProjectContext();
        project.Create(temp.Root, "Project");
        var resources = project.Resources!;
        string model = CreateModel(resources);
        Guid id = resources.ReadIdentity(model)!.Value;
        var draft = new XyrWorkflowDraft();
        var step = draft.Insert(XyrWorkflowSlot.Root(0), resources.CreateXyrModelInstruction(id));
        string workflow = resources.CreateXyrWorkflow("Mechanism", draft.Steps);
        File.Delete(model);
        Assert.Contains(resources.InspectReferences().Issues,
            i => i.Path == workflow && i.Kind == ProjectReferenceIssueKind.Missing);
        string wrong = resources.CreateXyrWorkflow("Other", []);
        Guid wrongId = resources.ReadIdentity(wrong)!.Value;
        File.WriteAllText(workflow, XyrWorkflowJson.SerializeDraft([step with { InstructionId = $"xyl.model:{wrongId:D}" }]));
        Assert.Contains(resources.InspectReferences().Issues,
            i => i.Path == workflow && i.Kind == ProjectReferenceIssueKind.WrongType);
    }

    private static string CreateModel(ProjectResources resources) =>
        resources.CreateXylMathModel("Model", XylMathModelJson.Deserialize("""
            {"name":"测试模型","inputs":{"x":2.5},"formulas":{"y":"x*3"},"outputs":["y"]}
            """));
}