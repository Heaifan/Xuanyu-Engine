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
    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _clock = new();

    public SimulationMenu(Window owner, Workbench wb)
    {
        _wb = wb;
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1d / Workbench.RuntimeFrameRate)
        };
        _timer.Tick += (_, _) => FlushFrame();
        owner.Closed += (_, _) => _timer.Stop();
        owner.KeyDown += (_, e) => RouteCameraKey(owner, e, true);
        owner.KeyUp += (_, e) => RouteCameraKey(owner, e, false);
        owner.Deactivated += (_, _) => wb.SetGameCameraKey(GameCameraKey.None, false);
    }

    private void RouteCameraKey(Window owner, KeyEventArgs e, bool down)
    {
        if (owner is EditorWindow { IsSimulationLabView: true } ||
            !_wb.IsSimulating || !_wb.CanNavigateRuntimeCamera || e.Source is TextBox ||
            (down && e.KeyModifiers != KeyModifiers.None)) return;
        var key = ViewportSharedHost.MapGameKey(e.Key);
        if (key == GameCameraKey.None) return;
        _wb.SetGameCameraKey(key, down);
        e.Handled = true;
    }

    public void Start()
    {
        _wb.StartSimulation();
        _clock.Restart();
        _timer.Start();
    }

    public void Stop()
    {
        _timer.Stop();
        _clock.Reset();
        _wb.StopSimulation();
    }

    private void FlushFrame()
    {
        if (!_wb.IsSimulating) { _timer.Stop(); _clock.Reset(); return; }
        TimeSpan elapsed = _clock.Elapsed;
        _clock.Restart();
        _wb.AdvanceSimulationFrame(elapsed);
    }

    public void TogglePause()
    {
        FlushFrame();
        _wb.SetSimulationPaused(!_wb.Simulation.IsPaused);
    }

    public void Step() => _wb.StepSimulationOnce();

    public void SetSpeed(decimal value)
    {
        FlushFrame();
        _wb.SetSimulationSpeed(value);
    }
}