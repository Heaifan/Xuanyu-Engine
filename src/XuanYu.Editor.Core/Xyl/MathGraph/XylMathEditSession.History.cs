using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.Xyl;

public sealed partial class XylMathEditSession
{
    private sealed record HistoryEntry(XylMathModelDefinition Definition, IReadOnlyDictionary<string, string> Renames);
    private readonly Stack<HistoryEntry> _undo = new(), _redo = new();
    public IReadOnlyDictionary<string, string> LastRenames { get; private set; } = new Dictionary<string, string>();
    private bool Commit(XylMathModelDefinition definition, IReadOnlyDictionary<string, string>? renames = null)
    {
        LastRenames = renames ?? new Dictionary<string, string>();
        if (Source == XylMathModelJson.Serialize(definition)) return false;
        _undo.Push(new(Definition, Reverse(LastRenames))); _redo.Clear(); Definition = definition; return true;
    }
    public bool Undo() => Move(_undo, _redo);
    public bool Redo() => Move(_redo, _undo);
    private bool Move(Stack<HistoryEntry> from, Stack<HistoryEntry> to)
    {
        if (!from.TryPop(out var entry)) return false;
        LastRenames = entry.Renames; to.Push(new(Definition, Reverse(LastRenames))); Definition = entry.Definition; return true;
    }
    private static IReadOnlyDictionary<string, string> Reverse(IReadOnlyDictionary<string, string> renames) =>
        renames.ToDictionary(p => p.Value, p => p.Key, StringComparer.Ordinal);
}