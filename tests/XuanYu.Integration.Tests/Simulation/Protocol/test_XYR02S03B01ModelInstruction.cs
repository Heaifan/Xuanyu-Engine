using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR02S03B01ModelInstruction
{
    [Fact]
    public void RealAssetProvidesPortsAndRunsInsideWorkflowAfterMove()
    {
        using var temp = new TestAssetProject();
        var project = new ProjectContext();
        project.Create(temp.Root, "Project");
        string path = CreateModel(project.Resources!);
        Guid id = project.Resources!.ReadIdentity(path)!.Value;
        project.Resources.Move(path, project.Resources.CreateDirectory(temp.Root, "Models"), "Renamed");
        project.Close();
        project.Open(temp.Root);
        var instruction = project.Resources!.CreateXyrModelInstruction(id);
        Assert.Equal($"xyl.model:{id:D}", instruction.Id);
        Assert.Equal("测试模型", instruction.DisplayName);
        Assert.Equal("2.5", instruction.Parameters.Single(p => p.Id == "in.x").DefaultValue);
        Assert.True(instruction.Parameters.Single(p => p.Id == "in.enabled").ExpectedBoolean);
        Assert.Equal(XyrWorkflowParameterKind.Name, instruction.Parameters.Single(p => p.Id == "out.y").Kind);
        var registry = XyrWorkflowRegistry.CreateDefault();
        registry.Register(instruction);
        var draft = CreateDraft(registry, instruction);
        string mode = "";
        var result = XyrWorkflowPreview.Run(draft, registry, null, null, text => mode = text);
        Assert.Equal(12d, result.Result.Outputs["answer"].AsNumber());
        Assert.True(result.Result.Outputs["flag"].AsBoolean());
        Assert.Contains("解释执行", mode);
        Assert.Contains(instruction.Id, mode);
        var trace = new XyrWorkflowTrace();
        XyrWorkflowPreview.Run(draft, registry, trace);
        var entry = Assert.Single(trace.Entries, e => e.InstructionId == instruction.Id);
        Assert.Equal(12d, entry.VariablesAfter["calculated"].AsNumber());
        Assert.True(entry.VariablesAfter["active"].AsBoolean());
    }

    [Fact]
    public void DefaultsAndTypeErrorsUseActualModelContract()
    {
        using var temp = new TestAssetProject();
        var project = new ProjectContext();
        project.Create(temp.Root, "Project");
        var resources = project.Resources!;
        var instruction = resources.CreateXyrModelInstruction(resources.ReadIdentity(CreateModel(resources))!.Value);
        var registry = XyrWorkflowRegistry.CreateDefault();
        registry.Register(instruction);
        var draft = new XyrWorkflowDraft();
        var model = draft.Insert(XyrWorkflowSlot.Root(0), instruction);
        Add(draft, registry, "output", "answer", "y");
        Assert.Equal(7.5d, XyrWorkflowPreview.Run(draft, registry).Result.Outputs["answer"].AsNumber());
        var args = new Dictionary<string, string>(model.Arguments) { ["in.x"] = "true" };
        draft.SetArguments(model.Id, args);
        Assert.Throws<XylModelException>(() => XyrWorkflowPreview.Run(draft, registry));
        Assert.Throws<XylModelException>(() => resources.CreateXyrModelInstruction(Guid.NewGuid()));
    }

    private static string CreateModel(ProjectResources resources) =>
        resources.CreateXylMathModel("Model", XylMathModelJson.Deserialize("""
            {"name":"测试模型","inputs":{"x":{"value":2.5,"unit":"m"},"enabled":true},
             "formulas":{"y":"x*3","ok":{"expression":"enabled","type":"boolean"}},"outputs":["y","ok"]}
            """));

    private static XyrWorkflowDraft CreateDraft(XyrWorkflowRegistry registry, XyrWorkflowInstruction instruction)
    {
        var draft = new XyrWorkflowDraft();
        Add(draft, registry, "set", "distance", "3");
        var step = draft.Insert(XyrWorkflowSlot.Root(1), instruction);
        draft.SetArguments(step.Id, new Dictionary<string, string>(step.Arguments)
        {
            ["in.x"] = "distance + 1", ["out.y"] = "calculated", ["out.ok"] = "active"
        });
        Add(draft, registry, "output", "answer", "calculated");
        Add(draft, registry, "output", "flag", "active");
        return draft;
    }

    private static void Add(XyrWorkflowDraft draft, XyrWorkflowRegistry registry, string kind, string name, string value)
    {
        var step = draft.Insert(XyrWorkflowSlot.Root(draft.Steps.Count), registry.Get(kind));
        draft.SetArguments(step.Id, new Dictionary<string, string> { ["name"] = name, ["value"] = value });
    }
}