using System.Text.Json;
using Avalonia.Input;

namespace XuanYu.Editor.UI.Top.Shortcuts;

internal sealed class ShortcutPreferences
{
    private sealed record StoredStroke(string Key, string Modifiers);
    private static readonly string FilePath = Path.GetFullPath(Path.Combine(
        AppContext.BaseDirectory, "../../../../..", "artifacts", "editor", "shortcuts.json"));
    internal static ShortcutPreferences Shared { get; } = Load();
    private readonly Dictionary<string, ShortcutStroke?> _overrides = [];
    internal event Action? Changed;

    internal ShortcutStroke? Get(string id)
    {
        if (_overrides.TryGetValue(id, out var value)) return value;
        return ShortcutCatalog.Commands.Single(c => c.Id == id).Default;
    }
    internal bool Matches(string id, KeyEventArgs e) => Get(id) is { } stroke && stroke.Matches(e);

    internal bool TrySet(string id, ShortcutStroke? stroke, out string error)
    {
        error = "";
        var command = ShortcutCatalog.Commands.Single(c => c.Id == id);
        if (stroke is { } assigned)
        {
            if (assigned.Key is Key.None or Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or
                Key.RightShift or Key.LeftAlt or Key.RightAlt)
            { error = "请按下包含普通按键的组合。"; return false; }
            if (assigned != command.Default && ShortcutCatalog.IsReserved(assigned))
            { error = "快捷键由现有编辑器命令保留。"; return false; }
            var conflict = ShortcutCatalog.Commands.FirstOrDefault(c => c.Id != id && Get(c.Id) == assigned);
            if (conflict is not null)
            { error = $"与 {conflict.Scope} / {conflict.Label} 冲突。"; return false; }
        }
        if (stroke == command.Default) _overrides.Remove(id); else _overrides[id] = stroke;
        Save(); Changed?.Invoke(); return true;
    }

    internal bool Reset(string id, out string error) =>
        TrySet(id, ShortcutCatalog.Commands.Single(c => c.Id == id).Default, out error);
    internal void Reset()
    {
        _overrides.Clear(); Save(); Changed?.Invoke();
    }

    private void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        var entries = _overrides.ToDictionary(x => x.Key, x => x.Value is { } stroke
            ? new StoredStroke(stroke.Key.ToString(), stroke.Modifiers.ToString()) : null);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(entries,
            new JsonSerializerOptions { WriteIndented = true }));
    }

    private static ShortcutPreferences Load()
    {
        var prefs = new ShortcutPreferences();
        if (!File.Exists(FilePath)) return prefs;
        try
        {
            var values = JsonSerializer.Deserialize<Dictionary<string, StoredStroke?>>(File.ReadAllText(FilePath));
            if (values is null) return prefs;
            var parsed = new Dictionary<string, ShortcutStroke?>();
            foreach (var (storedId, value) in values)
            {
                var id = storedId == "xyr.closeDocument" ? "workspace.closeDocument" : storedId;
                if (!ShortcutCatalog.Commands.Any(c => c.Id == id)) continue;
                if (value is null) { parsed[id] = null; continue; }
                if (!Enum.TryParse<Key>(value.Key, out var key) || !Enum.IsDefined(key) ||
                    !Enum.TryParse<KeyModifiers>(value.Modifiers, out var modifiers)) continue;
                parsed[id] = new ShortcutStroke(key, modifiers);
            }
            foreach (var (id, stroke) in parsed)
                if (stroke is null || !ShortcutCatalog.IsReserved(stroke.Value) ||
                    ShortcutCatalog.Commands.Single(c => c.Id == id).Default == stroke)
                    prefs._overrides[id] = stroke;
            bool changed;
            do
            {
                changed = false;
                foreach (var command in ShortcutCatalog.Commands)
                {
                    if (!prefs._overrides.TryGetValue(command.Id, out var stroke) || stroke is null) continue;
                    if (!ShortcutCatalog.Commands.Any(c => c.Id != command.Id && prefs.Get(c.Id) == stroke)) continue;
                    prefs._overrides.Remove(command.Id); changed = true;
                }
            } while (changed);
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException)
        { }
        return prefs;
    }
}