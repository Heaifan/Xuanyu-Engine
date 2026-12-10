using XuanYu.Runtime;
using XuanYu.World;

namespace XuanYu.Editor.Timeline;

public sealed class EditorSimulationTimeline
{
    private SimulationSession? _session;
    private WorldScene? _world;
    public EditorTimelineWindow Window { get; private set; } = new(30);

    public bool Refresh(SimulationSession session)
    {
        bool reset = !ReferenceEquals(_session, session) || !ReferenceEquals(_world, session.RunningWorld);
        if (reset)
        {
            _session = session;
            _world = session.RunningWorld;
            Window = new(session.TickRate);
        }
        long tick = session.IsRunning ? session.TickCount : 0;
        if (!reset && Window.LiveTick == tick) return false;
        Window.SetLiveTick(tick);
        return true;
    }
}