using Avalonia.Controls;

namespace XuanYu.Editor.UI.Top.Simulation;

internal sealed partial class SimulationMenu
{
    internal static readonly decimal[] SpeedOptions = [0.5m, 1m, 2m, 5m, 10m];

    public MenuItem[] Create()
    {
        var start = new MenuItem { Header = "开始模拟" };
        var stop = new MenuItem { Header = "停止模拟" };
        var pause = new MenuItem { Header = "暂停模拟" };
        var step = new MenuItem { Header = "单步推进" };
        var speed = new MenuItem { ItemsSource = SpeedOptions.Select(CreateSpeedItem).ToArray() };
        var seed = new MenuItem();
        var trace = new MenuItem();
        start.Click += (_, _) => Start();
        stop.Click += (_, _) => Stop();
        pause.Click += (_, _) => TogglePause();
        step.Click += (_, _) => Step();
        seed.Click += async (_, _) => await OpenRandomSeedAsync();
        trace.Click += (_, _) => _wb.SetSimulationMechanismTracing(!_wb.SimulationMechanismTracing);
        void Refresh()
        {
            bool running = _wb.IsSimulating;
            start.IsVisible = !running;
            stop.IsVisible = pause.IsVisible = speed.IsVisible = running;
            step.IsVisible = running && _wb.Simulation.IsPaused;
            pause.Header = _wb.Simulation.IsPaused ? "恢复模拟" : "暂停模拟";
            speed.Header = $"模拟倍速（{_wb.Simulation.Speed}×）";
            seed.IsVisible = running || _wb.Project.Current is not null;
            seed.Header = running ? "查看本次随机种子" :
                _wb.SimulationSeed is ulong value ? $"随机种子（{value}）" : "随机种子（自动）";
            trace.Header = _wb.SimulationMechanismTracing ? "关闭机制执行追踪" : "开启机制执行追踪";
        }
        _wb.Changed += Refresh;
        _wb.Project.Changed += Refresh;
        Refresh();
        return [start, seed, trace, pause, step, speed, stop];
    }

    private MenuItem CreateSpeedItem(decimal value)
    {
        var item = new MenuItem { Header = $"{value}×" };
        item.Click += (_, _) => SetSpeed(value);
        return item;
    }
}