using System.Globalization;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private void RunDraft()
    {
        RequireDiagnosticIdle();
        Notice("开始试运行：隔离世界（字段指令使用当前项目场景快照），固定种子 42，推进 1 Tick。");
        var trace = new XyrWorkflowTrace();
        string summary;
        try
        {
            var execution = XyrWorkflowPreview.Run(_draft, _registry, trace, null, label => Notice(label), _world());
            foreach (var pair in execution.Result.Outputs)
                Notice($"输出：{pair.Key} = {TraceValue(pair.Value)}");
            summary = $"试运行完成：Tick {execution.Tick}，{execution.Result.Outputs.Count} 项输出；未修改项目世界。";
        }
        catch (Exception error)
        {
            summary = "试运行失败：" + error.Message;
            var failed = trace.Entries.LastOrDefault(entry => entry.Error is not null);
            if (failed is not null) Notice($"异常指令：{failed.DisplayName} / {failed.StepId}");
        }
        Notice(summary);
        Notice($"运行追踪：共 {trace.Entries.Count} 条实际执行记录。");
        OpenDiagnostics(false).ShowTrace(trace, summary);
    }

    private static string TraceValue(XylValue value) => value.IsBoolean
        ? (value.AsBoolean() ? "true" : "false") : value.AsNumber().ToString("R", CultureInfo.InvariantCulture);
}