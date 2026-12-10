using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal sealed partial class SimulationTimelinePanel
{
    private Panel BuildTransport()
    {
        var controls = EditorTimelineChrome.Commands();
        controls.Children.Add(EditorTimelineChrome.Button("定位模拟起点", EditorTimelineChrome.FirstGlyph, () => LocateTick(0)));
        controls.Children.Add(EditorTimelineChrome.Button("上一个事件", EditorTimelineChrome.PreviousKeyGlyph, () => JumpEvent(false)));
        controls.Children.Add(EditorTimelineChrome.Button("上一 Tick", EditorTimelineChrome.PreviousStepGlyph,
            () => LocateTick(Math.Max(0, _view.Window.CursorTick - 1))));
        controls.Children.Add(EditorTimelineChrome.TransportSlot(_start, _pause));
        controls.Children.Add(_step);
        controls.Children.Add(EditorTimelineChrome.Button("下一个事件", EditorTimelineChrome.NextKeyGlyph, () => JumpEvent(true)));
        controls.Children.Add(EditorTimelineChrome.Button("最后已知时间点", EditorTimelineChrome.LastGlyph,
            () => LocateTick(Math.Max(_view.Window.LiveTick, _events.LastDueTick))));
        controls.Children.Add(_stop);
        return controls;
    }

    private void LocateTick(long tick)
    {
        _view.LocateTick(tick);
        _view.Focus();
    }

    private void NextTick()
    {
        _menu.PauseForTimelineSeek();
        var session = _wb.Simulation;
        if (session.IsRunning && session.Fault is not null) return;
        long cursor = _view.Window.CursorTick;
        if (session.IsRunning && cursor == session.TickCount) _menu.Step();
        else LocateTick(cursor + 1);
    }

    private void JumpEvent(bool next)
    {
        var tick = _events.FindEventTick(_view.Window.CursorTick, next, _wb.Simulation.OldestHistoryTick);
        if (tick is long target) LocateTick(target);
        else _wb.Log.Write(next ? "[XYR/时间轴] 无下一个匹配事件。" : "[XYR/时间轴] 无上一个匹配事件。");
    }
}