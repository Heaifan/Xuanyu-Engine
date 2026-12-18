using System.Text.Json;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR02C02B02Editing
{
    private readonly XyrWorkflowRegistry _registry = XyrWorkflowRegistry.CreateDefault();
    private readonly XyrWorkflowDraft _draft = new();

    [Fact]
    public void CatalogAndInsertionShareRegistry()
    {
        string catalog = XyrInstructionCatalog.Describe(_registry);
        using var json = JsonDocument.Parse(catalog);
        var items = json.RootElement.GetProperty("instructions");
        Assert.Equal(_registry.Instructions.Count, items.GetArrayLength());
        foreach (var item in items.EnumerateArray())
        {
            var def = _registry.Get(item.GetProperty("id").GetString()!);
            Assert.False(string.IsNullOrWhiteSpace(def.Description));
            var draft = new XyrWorkflowDraft();
            var step = draft.Insert(XyrWorkflowSlot.Root(0), def);
            foreach (var p in item.GetProperty("parameters").EnumerateArray())
            {
                Assert.False(string.IsNullOrWhiteSpace(p.GetProperty("help").GetString()));
                Assert.Equal(step.Arguments[p.GetProperty("id").GetString()!], p.GetProperty("defaultValue").GetString());
            }
        }
        Assert.False(_registry.Get("math.abs").Parameters.Single(p => p.Id == "value").ExpectedBoolean);
        foreach (string id in new[] { "trigger.periodic", "trigger.event" })
        {
            var draft = new XyrWorkflowDraft();
            draft.Insert(XyrWorkflowSlot.Root(0), _registry.Get(id));
            draft.Insert(XyrWorkflowSlot.Root(1), _registry.Get("output"));
            XyrWorkflowPreview.Run(draft, _registry);
        }
        Export("instructions.json", catalog);
    }

    [Fact]
    public void EditApplySourceSaveReopenAndRun()
    {
        var set = _draft.Insert(XyrWorkflowSlot.Root(0), _registry.Get("set"));
        _draft.SetArguments(set.Id, Args("x", "-7"));
        var abs = _draft.Insert(XyrWorkflowSlot.Root(1), _registry.Get("math.abs"));
        _draft.SetDetails(abs.Id, Args("magnitude", "x - 2"), "距离");
        var output = _draft.Insert(XyrWorkflowSlot.Root(2), _registry.Get("output"));
        _draft.SetArguments(output.Id, Args("result", "magnitude"));
        Assert.Equal(new[] { "x" }, _draft.AvailableVariables(abs.Id));
        Assert.Equal(new[] { "magnitude", "x" }, _draft.AvailableVariables(output.Id));
        Assert.Equal(_draft.AssignedNames("set"), _draft.AssignedNames("math.abs"));
        Assert.Equal(new[] { "result" }, _draft.AssignedNames("output"));
        string source = XyrWorkflowJson.SerializeDraft(_draft.Steps);
        Assert.Contains("x - 2", source);
        _draft.ApplySource(source.Replace("x - 2", "x - 5"));
        Assert.Equal("x - 5", _draft.Find(abs.Id).Step.Arguments["value"]);
        var valid = _draft.Steps;
        Assert.Throws<ArgumentException>(() => _draft.ApplySource(source.Replace("math.abs", "unknown")));
        Assert.Same(valid, _draft.Steps);
        _draft.Undo();
        Assert.Equal(9d, XyrWorkflowPreview.Run(_draft, _registry).Result.Outputs["result"].AsNumber());
        _draft.Redo();
        using var temp = new TestAssetProject();
        var project = new ProjectContext();
        project.Create(temp.Root, "Project");
        string path = project.Resources!.CreateXyrWorkflow("距离", _draft.Steps);
        Guid id = project.Resources.ReadIdentity(path)!.Value;
        project.Close();
        project.Open(temp.Root);
        var reopened = project.Resources!.OpenXyrWorkflow(path);
        Assert.Equal(id, reopened.AssetId);
        _draft.Load(reopened.Steps);
        Assert.Equal("距离", _draft.Find(abs.Id).Step.Comment);
        string example = XyrWorkflowJson.Serialize(_draft.Steps);
        _draft.Load(XyrWorkflowJson.Deserialize(example));
        string mode = "";
        var result = XyrWorkflowPreview.Run(_draft, _registry, null, null, text => mode = text);
        Assert.Contains("分段编译", mode);
        Assert.Equal(12d, result.Result.Outputs["result"].AsNumber());
        var trace = new XyrWorkflowTrace();
        XyrWorkflowPreview.Run(_draft, _registry, trace, null, text => mode = text);
        Assert.Contains("Trace", mode);
        Assert.Equal(abs.Id, trace.Entries[1].StepId);
        Export("example.json", example);
    }

    private static Dictionary<string, string> Args(string name, string value) =>
        new() { ["name"] = name, ["value"] = value };

    private static void Export(string name, string source)
    {
        if (Environment.GetEnvironmentVariable("XYR_B02_EXPORT") is { Length: > 0 } directory)
            File.WriteAllText(Path.Combine(directory, name), source);
    }
}