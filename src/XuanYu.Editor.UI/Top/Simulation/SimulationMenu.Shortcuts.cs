using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Editor.UI.Top.Shortcuts;

namespace XuanYu.Editor.UI.Top.Simulation;

internal sealed partial class SimulationMenu
{
    private void RouteSimulationShortcut(KeyEventArgs e)
    {
        if (ShortcutBlocked(e)) return;
        bool running = _wb.IsSimulating, paused = running && _wb.Simulation.IsPaused;
        bool ready = !_wb.RequireProjectForWorkspace || _wb.Project.Current is not null;
        var shortcuts = ShortcutPreferences.Shared;
        Action? action = null;
        if (shortcuts.Matches("simulation.start", e) && ((!running && ready) || paused))
            action = !running ? Start : TogglePause;
        else if (shortcuts.Matches("simulation.pause", e) && running && !paused)
            action = TogglePause;
        else if (shortcuts.Matches("simulation.stop", e) && running) action = Stop;
        else if (shortcuts.Matches("simulation.step", e) && paused) action = Step;
        if (action is null) return;
        e.Handled = true; action();
    }
}