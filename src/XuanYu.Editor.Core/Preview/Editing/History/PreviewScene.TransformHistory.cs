using XuanYu.World;

namespace XuanYu.Editor.Preview;

public sealed partial class PreviewScene
{
    private readonly record struct EditChange(Action Undo, Action Redo);
    private readonly Stack<EditChange> _transformUndo = new(), _transformRedo = new();
    private (Guid Id, Dictionary<Guid, Transform> Before)? _transformEdit;
    public bool CanUndoTransform => _transformEdit is null && _transformUndo.Count > 0;
    public bool CanRedoTransform => _transformEdit is null && _transformRedo.Count > 0;
    public event Action? TransformHistoryReplayed;

    public void BeginTransformEdit(Guid id)
    {
        if (_transformEdit is not null) throw new InvalidOperationException("已有变换操作正在进行。");
        if (World.Find(id) is null) throw new KeyNotFoundException($"实体不存在：{id}");
        _transformEdit = (id, CaptureLayout(id));
        Publish();
    }

    public void EndTransformEdit(bool commit)
    {
        if (_transformEdit is not { } edit) return;
        _transformEdit = null;
        bool changed = edit.Before.Any(p => World.Find(p.Key)!.Transform != p.Value);
        if (commit && changed) RecordTransform(edit.Before);
        else if (changed) ApplyTransforms(edit.Before);
        Publish();
        if (!commit && changed) TransformHistoryReplayed?.Invoke();
    }

    private void RecordTransform(Dictionary<Guid, Transform> before)
    {
        var after = before.Keys.ToDictionary(id => id, id => World.Find(id)!.Transform);
        if (before.Any(p => after[p.Key] != p.Value))
            RecordEdit(() => ApplyTransforms(before), () => ApplyTransforms(after));
    }

    private void RecordEdit(Action undo, Action redo)
    {
        _transformUndo.Push(new(undo, redo));
        _transformRedo.Clear();
    }

    public void UndoTransform()
    {
        if (!CanUndoTransform) return;
        var change = _transformUndo.Pop();
        change.Undo();
        _transformRedo.Push(change);
        Publish();
        TransformHistoryReplayed?.Invoke();
    }

    public void RedoTransform()
    {
        if (!CanRedoTransform) return;
        var change = _transformRedo.Pop();
        change.Redo();
        _transformUndo.Push(change);
        Publish();
        TransformHistoryReplayed?.Invoke();
    }

    private void ClearTransformHistory()
    {
        _transformEdit = null;
        _transformUndo.Clear();
        _transformRedo.Clear();
    }
}