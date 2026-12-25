using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorSourceCore
{
    public void BindLive(DispatcherTimer timer, Func<bool> changed, Action flush, Action position)
    {
        timer.Tick += (_, _) => { timer.Stop(); flush(); };
        TextChanged += (_, _) =>
        {
            timer.Stop();
            if (changed()) timer.Start();
            position();
        };
        TextArea.Caret.PositionChanged += (_, _) => position();
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.KeyModifiers != KeyModifiers.Control || e.Key != Key.Enter) return;
            e.Handled = true; timer.Stop(); flush();
        }, RoutingStrategies.Tunnel);
    }
}
