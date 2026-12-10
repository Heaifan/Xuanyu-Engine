using XuanYu.World;

namespace XuanYu.Runtime;

public sealed partial class SimulationSession
{
    public const int TicksPerSecond = 30;
    private readonly WorldScene _source;
    private readonly XyrScheduler _scheduler = new();

    public WorldScene? RunningWorld { get; private set; }
    public bool IsRunning => RunningWorld is not null;
    public int TickRate { get; }
    public long TickCount { get; private set; }
    public double ElapsedSeconds => (double)TickCount / TickRate;

    public SimulationSession(WorldScene source, int tickRate = TicksPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tickRate);
        _source = source;
        TickRate = tickRate;
    }

    public void RegisterMechanism(string id, int periodTicks, int order,
        Action<XyrTickContext> execute)
    {
        if (IsRunning)
            throw new InvalidOperationException("请在开始模拟前注册机制。");
        _scheduler.Register(id, periodTicks, order, execute);
    }

    public void Start()
    {
        if (IsRunning)
            throw new InvalidOperationException("模拟已经启动。");
        RunningWorld = _source.Clone();
        TickCount = 0;
        IsPaused = false;
        Speed = 1m;
        _pendingTickUnits = 0m;
        Fault = null;
        _eventBus = new XyrEventBus();
        _eventQueue = new XyrEventQueue(_eventBus);
    }

    public void Step() => ExecuteTick(RequireWorld());

    public void Stop()
    {
        RequireWorld();
        RunningWorld = null;
        _history = null;
        IsPaused = false;
        _eventQueue = null;
        _eventBus = null;
    }

    private WorldScene RequireWorld() => RunningWorld ??
        throw new InvalidOperationException("模拟尚未启动。");
}