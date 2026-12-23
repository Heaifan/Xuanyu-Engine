using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public sealed partial class XylObjectEditDocument
{
    private readonly Stack<string> _undo = new(), _redo = new();
    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;
    private void Replace(XylExperimentObject item) => Change(() => _objects.Replace(item));
    private void Change(Action action)
    {
        string before = Source;
        action();
        if (before == Source) return;
        _undo.Push(before); _redo.Clear();
    }
    public bool Undo() => MoveHistory(_undo, _redo);
    public bool Redo() => MoveHistory(_redo, _undo);
    internal void AddLoadedDefinition(XylExperimentObject item) { _objects.Add(item); ClearHistory(); }
    internal void ReplaceLoaded(XylExperimentObject item) { _objects.Replace(item); ClearHistory(); }
    public void ClearHistory() { _undo.Clear(); _redo.Clear(); }
    private bool MoveHistory(Stack<string> from, Stack<string> to)
    {
        if (!from.TryPop(out var source)) return false;
        to.Push(Source);
        _objects = XylExperimentJson.ApplyObjectSource(source, new XylExperimentObjects());
        return true;
    }
}