using Avalonia.Controls;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    internal void RunDiagnosticFast() => Run(() =>
    {
        RequireDiagnosticIdle(); FlushInline(); RequireSourceClean(); RunFastDraft();
    });

    private void RunFastDraft()
    {
        ClearDiagnostics();
        var body = EditorInspectorStyles.CreateBody();
        Notice("开始高速运行：独立空世界，固定种子 42，推进 1 Tick；不生成指令追踪。");
        try
        {
            var execution = XyrWorkflowPreview.Run(_draft, _registry, null, mode =>
            {
                string label = mode == XyrWorkflowExecutionMode.Compiled ? "分段编译" : "解释执行（自定义指令）";
                Notice("[B04/F02] 执行模式：" + label);
                body.Children.Add(Hint("执行模式：" + label));
            });
            body.Children.Add(Hint($"运行完成：Tick {execution.Tick}，{execution.Result.Outputs.Count} 项输出。"));
            body.Children.Add(ValueRow("类型", "名称", "执行前", "执行后", false, true));
            foreach (var pair in execution.Result.Outputs)
            {
                body.Children.Add(ValueRow("输出", pair.Key, "—", TraceValue(pair.Value), false, false));
                Notice($"输出：{pair.Key} = {TraceValue(pair.Value)}");
            }
            Notice("[B04/F02] 高速运行完成，未修改项目世界。");
        }
        catch (Exception error)
        {
            body.Children.Add(Hint("高速运行失败：" + error.Message));
            Notice("[B04/F02] 高速运行失败：" + error.Message);
        }
        body.Children.Add(Hint("逐指令记录、断点与变量监视请使用试运行或调试。"));
        _bottom.ShowMechanismDiagnostics(EditorInspectorStyles.Scroll(body), new StackPanel());
    }
}