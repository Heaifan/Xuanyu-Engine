using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace XuanYu.Editor.UI.Top.Shortcuts;

internal static class ShortcutInput
{
    internal static bool MatchesShortcut(string id, KeyEventArgs e) => ShortcutPreferences.Shared.Matches(id, e);

    internal static bool IsShortcutTextInput(KeyEventArgs e) =>
        e.Source is Visual visual && visual.GetSelfAndVisualAncestors().Any(
            a => a is TextBox or NumericUpDown or ComboBox or EditorSourceCore);

    internal static bool ShortcutBlocked(KeyEventArgs e) => e.Handled || IsShortcutTextInput(e);

    internal static bool IsSaveShortcut(KeyEventArgs e) => !e.Handled && MatchesShortcut("asset.saveCurrent", e) &&
        (!IsShortcutTextInput(e) || e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Alt));

    internal static bool IsRedoShortcut(KeyEventArgs e) => MatchesShortcut("edit.redo", e) ||
        (ShortcutPreferences.Shared.Get("edit.redo") == new ShortcutStroke(Key.Y, KeyModifiers.Control) &&
         e.Key == Key.Z && e.KeyModifiers == (KeyModifiers.Control | KeyModifiers.Shift));

    internal static string ShortcutHint(string label, string id) =>
        $"{label}    {ShortcutPreferences.Shared.Get(id)?.ToString() ?? "未绑定"}";
}