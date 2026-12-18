using XuanYu.World;

namespace XuanYu.Runtime;

public sealed partial class SimulationSession
{
    private XyrEventBus? _eventBus;
    private XyrEventQueue? _eventQueue;

    public XyrEventBus EventBus => _eventBus ??
        throw new InvalidOperationException("模拟尚未启动。");
    public XyrEventQueue EventQueue => _eventQueue ??
        throw new InvalidOperationException("模拟尚未启动。");
    public Exception? Fault { get; private set; }

    private void ExecuteTick(WorldScene world)
    {
        RequireHealthyRun();
        var queue = EventQueue;
        try
        {
            CaptureHistory(world);
            // 当前边界的预约必须在 TickCount 增加前执行，包括 Tick 0。
            queue.AdvanceTo(TickCount);
            TickCount++;
            queue.AdvanceTo(TickCount);
            _scheduler.Execute(world, TickCount, TickRate, Random);
            // 周期机制可能新增零延迟预约；本 Tick 结束前分发。
            queue.AdvanceTo(TickCount);
        }
        catch (Exception error)
        {
            Fault = error;
            IsPaused = true;
            throw;
        }
    }

    private void RequireHealthyRun()
    {
        if (Fault is not null)
            throw new InvalidOperationException("模拟执行失败，请停止后重新启动。", Fault);
    }
}