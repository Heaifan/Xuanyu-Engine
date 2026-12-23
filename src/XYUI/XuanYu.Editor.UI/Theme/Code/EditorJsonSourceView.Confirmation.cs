using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorJsonSourceView
{
    internal static void BindConfirmed(TextBox source, DispatcherTimer timer, Func<bool> changed,
        Action confirm, Action position)
    {
        BindLive(source, timer, () => { changed(); return false; }, confirm, position);
        source.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.Control)
            { e.Handled = true; confirm(); }
        };
    }
}