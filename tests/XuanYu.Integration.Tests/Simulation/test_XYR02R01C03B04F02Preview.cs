using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Integration.Tests;

public sealed class test_XYR02R01C03B04F02Preview
{
    [Fact]
    public void PreviewUsesCompiledModeAndCurrentJsonAfterEdit()
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        var draft = new XyrWorkflowDraft();
        var step = draft.Insert(XyrWorkflowSlot.Root(0), registry.Get("output"));
        draft.SetArguments(step.Id, new Dictionary<string, string> { ["name"] = "result", ["value"] = "5" });
        var mode = XyrWorkflowExecutionMode.Interpreted;
        var first = XyrWorkflowPreview.Run(draft, registry, null, value => mode = value);
        Assert.Equal(XyrWorkflowExecutionMode.Compiled, mode);
        Assert.Equal(5d, first.Result.Outputs["result"].AsNumber());
        string source = XyrWorkflowJson.SerializeDraft(draft.Steps);
        draft.ApplySource(source.Replace("\"5\"", "\"6\"", StringComparison.Ordinal));
        var second = XyrWorkflowPreview.Run(draft, registry);
        Assert.Equal(6d, second.Result.Outputs["result"].AsNumber());
        var trace = new XyrWorkflowTrace();
        var traced = XyrWorkflowPreview.Run(draft, registry, trace, value => mode = value);
        Assert.Equal(XyrWorkflowExecutionMode.Traced, mode);
        Assert.Equal(6d, traced.Result.Outputs["result"].AsNumber());
        Assert.Equal(step.Id, Assert.Single(trace.Entries).StepId);
        Assert.Equal(5d, first.Result.Outputs["result"].AsNumber());
    }
}