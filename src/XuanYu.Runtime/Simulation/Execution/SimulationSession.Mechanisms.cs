namespace XuanYu.Runtime;

public sealed partial class SimulationSession
{
    // 仅供诊断观察；影响模拟状态的联动使用模拟事件。
    public event Action<XyrMechanismExecution>? MechanismExecuted;

    public void RegisterMechanism(XyrMechanismDefinition definition, int periodTicks, int order,
        Func<XyrMechanismContext, XyrMechanismResult> execute)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(execute);
        RegisterMechanism(definition.Id, periodTicks, order, tick => ExecuteMechanism(
            new XyrMechanismContext(definition, tick.World, tick.Tick, tick.TickRate,
                tick.PeriodTicks, tick.Random, EventBus, EventQueue), execute));
    }

    private void ExecuteMechanism(XyrMechanismContext context,
        Func<XyrMechanismContext, XyrMechanismResult> execute)
    {
        var result = execute(context);
        var execution = new XyrMechanismExecution(context.Definition.Id, context.Tick, result);
        RecordMechanismExecution(execution);
        MechanismExecuted?.Invoke(execution);
    }
}