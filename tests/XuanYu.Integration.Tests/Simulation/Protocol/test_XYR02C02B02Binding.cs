using System.Text.Json;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR02C02B02Binding
{
    private sealed record Binding(Guid ModelId, string Input, string Source, string Output);

    [Fact]
    public void BindWorkflowOutputToMovedModelAfterReopen()
    {
        using var temp = new TestAssetProject();
        var project = new ProjectContext();
        project.Create(temp.Root, "Project");
        var resources = project.Resources!;
        var definition = XylMathModelJson.Deserialize("""
            {"name":"资产模型","inputs":{"x":2},"formulas":{"y":"x*3"},"outputs":["y"]}
            """);
        string path = resources.CreateXylMathModel("Triple", definition);
        Guid id = resources.ReadIdentity(path)!.Value;
        string json = JsonSerializer.Serialize(new Binding(id, "x", "distance", "y"));
        resources.Move(path, resources.CreateDirectory(temp.Root, "Models"), "Renamed");
        project.Close();
        project.Open(temp.Root);
        var binding = JsonSerializer.Deserialize<Binding>(json)!;
        var model = project.Resources!.LoadXylModel(binding.ModelId);
        Assert.Equal(6d, model.Evaluate()[binding.Output].AsNumber());
        var registry = XyrWorkflowRegistry.CreateDefault();
        var draft = new XyrWorkflowDraft();
        var abs = draft.Insert(XyrWorkflowSlot.Root(0), registry.Get("math.abs"));
        draft.SetArguments(abs.Id, new Dictionary<string, string> { ["name"] = "a", ["value"] = "-7" });
        var output = draft.Insert(XyrWorkflowSlot.Root(1), registry.Get("output"));
        draft.SetArguments(output.Id, new Dictionary<string, string> { ["name"] = "distance", ["value"] = "a" });
        var values = XyrWorkflowPreview.Run(draft, registry).Result.Outputs;
        var inputs = new Dictionary<string, XylValue> { [binding.Input] = values[binding.Source] };
        Assert.Equal(21d, model.Evaluate(inputs)[binding.Output].AsNumber());
        Assert.Throws<XylModelException>(() => project.Resources.LoadXylModel(Guid.NewGuid()));
        Assert.Throws<XylModelException>(() => model.Evaluate(values));
        inputs[binding.Input] = XylValue.FromBoolean(true);
        Assert.Throws<XylModelException>(() => model.Evaluate(inputs));
    }

    [Fact]
    public void PreviewDisplaysActualFallbackReason()
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        registry.Register(registry.Get("math.abs") with { Id = "test.abs", Compile = null });
        var draft = new XyrWorkflowDraft();
        var step = draft.Insert(XyrWorkflowSlot.Root(0), registry.Get("test.abs"));
        string mode = "";
        XyrWorkflowPreview.Run(draft, registry, null, null, text => mode = text);
        Assert.Contains("解释执行", mode);
        Assert.Contains("test.abs", mode);
        Assert.Contains(step.Id.ToString(), mode);
        Assert.Contains("未提供编译发射器", mode);
    }
}
