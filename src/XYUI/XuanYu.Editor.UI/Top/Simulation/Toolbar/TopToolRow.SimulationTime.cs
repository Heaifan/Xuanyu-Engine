using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.UI.Top.Simulation;

namespace XuanYu.Editor.UI;

internal sealed partial class TopToolRow
{
    private Button _pauseSimulation = null!, _resumeSimulation = null!, _stepSimulation = null!;
    private readonly ComboBox _simulationSpeed = new()
    {
        MinWidth = 72, Height = 28, Focusable = false,
        VerticalAlignment = VerticalAlignment.Center
    };
    private readonly TextBlock _simulationTime = new()
    {
        FontSize = 12, Foreground = EditorTheme.TextMain,
        VerticalAlignment = VerticalAlignment.Center
    };

    private void BuildSimulationTimeControls(SimulationMenu simulation)
    {
        _start = Add(_globalSimulation, "开始", simulation.Start);
        _pauseSimulation = Add(_globalSimulation, "暂停", simulation.TogglePause);
        ConfigureCompactTool(_pauseSimulation, "暂停", "M5 2V14 M11 2V14", toolbar: true);
        _resumeSimulation = Add(_globalSimulation, "恢复", simulation.TogglePause);
        ConfigureCompactTool(_resumeSimulation, "恢复", EditorIconPaths.Play, toolbar: true);
        _stop = Add(_globalSimulation, "停止", simulation.Stop);
        _stepSimulation = Add(_globalSimulation, "单步", simulation.Step);
        ConfigureCompactTool(_stepSimulation, "单步", "M3 2L11 8L3 14Z M13 2V14", toolbar: true);
        _simulationSpeed.ItemsSource = SimulationMenu.SpeedOptions.Select(value => $"{value}×").ToArray();
        ToolTip.SetTip(_simulationSpeed, "模拟倍速");
        _simulationSpeed.SelectionChanged += (_, _) =>
        {
            int index = _simulationSpeed.SelectedIndex;
            if (!_wb.IsSimulating || index < 0) return;
            decimal value = SimulationMenu.SpeedOptions[index];
            if (_wb.Simulation.Speed != value) simulation.SetSpeed(value);
        };
        _globalSimulation.Children.Add(_simulationSpeed);
        _globalSimulation.Children.Add(_simulationTime);
        RefreshSimulationTimeControls();
    }

    private void RefreshSimulationTimeControls()
    {
        var session = _wb.Simulation;
        bool running = session.IsRunning, paused = running && session.IsPaused;
        bool ready = !_wb.RequireProjectForWorkspace || _wb.Project.Current is not null;
        _start.IsVisible = !paused;
        _start.IsEnabled = ready && !running;
        _resumeSimulation.IsVisible = paused;
        _pauseSimulation.IsEnabled = running && !paused;
        _stop.IsEnabled = running;
        _stepSimulation.IsEnabled = paused;
        _simulationSpeed.IsVisible = _simulationTime.IsVisible = running;
        int index = Array.IndexOf(SimulationMenu.SpeedOptions, session.Speed);
        if (_simulationSpeed.SelectedIndex != index) _simulationSpeed.SelectedIndex = index;
        long seconds = session.TickCount / session.TickRate;
        _simulationTime.Text = $"{seconds / 3600:00}:{seconds / 60 % 60:00}:{seconds % 60:00}  ·  Tick {session.TickCount}";
        ToolTip.SetTip(_simulationTime, $"模拟时间：{session.ElapsedSeconds:0.00} s");
    }
}