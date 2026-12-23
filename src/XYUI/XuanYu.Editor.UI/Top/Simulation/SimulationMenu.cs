using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Editor.Camera;
using Avalonia.Threading;
using XuanYu.Editor.Pages;

namespace XuanYu.Editor.UI.Top.Simulation;

internal sealed partial class SimulationMenu
{
    private readonly Workbench _wb;
    private readonly Window _owner;
    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _clock = new();
    internal event Action? FrameAdvanced;

    public SimulationMenu(Window owner, Workbench wb)
    {
        _wb = wb;
        _owner = owner;
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1d / Workbench.RuntimeFrameRate)
        };
        _timer.Tick += (_, _) => FlushFrame();
        owner.Closed += (_, _) => _timer.Stop();
        owner.KeyDown += (_, e) =>
        {
            if (!e.Handled) RouteSimulationShortcut(e);
            if (!e.Handled) RouteCameraKey(owner, e, true);
        };
        owner.KeyUp += (_, e) => RouteCameraKey(owner, e, false);
        owner.Deactivated += (_, _) => wb.SetGameCameraKey(GameCameraKey.None, false);
    }

    private void RouteCameraKey(Window owner, KeyEventArgs e, bool down)
    {
        if (owner is EditorWindow { IsSimulationLabView: true } ||
            !_wb.IsSimulating || !_wb.CanNavigateRuntimeCamera || (down && ShortcutBlocked(e)) ||
            (down && e.KeyModifiers != KeyModifiers.None)) return;
        var key = ViewportSharedHost.MapGameKey(e.Key);
        if (key == GameCameraKey.None) return;
        _wb.SetGameCameraKey(key, down);
        e.Handled = true;
    }

    public void Start()
    {
        long target = TimelineCursor?.Invoke() ?? 0;
        _seekTarget = target > 0 ? target : null;
        _wb.StartSimulation();
        if (_seekTarget is long tick) LogSeek(tick);
        _clock.Restart();
        _timer.Start();
    }

    public void Stop()
    {
        _seekTarget = null;
        _timer.Stop();
        _clock.Reset();
        _wb.StopSimulation();
    }

    private void FlushFrame()
    {
        if (!_wb.IsSimulating) { _seekTarget = null; _timer.Stop(); _clock.Reset(); return; }
        if (_seekTarget is long target) { FlushSeekFrame(target); return; }
        TimeSpan elapsed = _clock.Elapsed;
        _clock.Restart();
        _wb.AdvanceSimulationFrame(elapsed);
        FrameAdvanced?.Invoke();
    }

    public void TogglePause()
    {
        if (_wb.Simulation.IsPaused) ResumeFromTimeline();
        else PauseForTimelineSeek();
    }

    public void Step()
    {
        if (TimelineCursor is { } cursor && cursor() != _wb.Simulation.TickCount)
        { _wb.Log.Write("[XYR/时间轴] 请先播放至目标，或跟随当前时间后单步。"); return; }
        _wb.StepSimulationOnce();
    }

    public void SetSpeed(decimal value)
    {
        if (_seekTarget is null) FlushFrame();
        _wb.SetSimulationSpeed(value);
    }
}