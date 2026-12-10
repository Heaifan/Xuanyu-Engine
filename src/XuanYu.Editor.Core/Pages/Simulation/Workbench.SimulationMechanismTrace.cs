using System.Globalization;
using XuanYu.Runtime;

namespace XuanYu.Editor.Pages;

public sealed partial class Workbench
{
    public bool SimulationMechanismTracing { get; private set; }

    public void SetSimulationMechanismTracing(bool enabled)
    {
        SimulationMechanismTracing = enabled;
        Log.Write(enabled ? "[XYR/机制] 执行追踪已开启" : "[XYR/机制] 执行追踪已关闭");
        Changed?.Invoke();
    }

    private void TraceMechanismExecution(XyrMechanismExecution execution)
    {
        if (!SimulationMechanismTracing) return;
        var outputs = execution.Result.Outputs;
        string text = outputs.Count == 0 ? "无输出" : string.Join("，", outputs.Select(pair =>
            pair.Key + "=" + (pair.Value.IsBoolean ? (pair.Value.AsBoolean() ? "true" : "false") :
                pair.Value.AsNumber().ToString("R", CultureInfo.InvariantCulture))));
        Log.Write($"[XYR/机制] Tick {execution.Tick} | {execution.MechanismId} | 执行完成 | {text}");
    }
}