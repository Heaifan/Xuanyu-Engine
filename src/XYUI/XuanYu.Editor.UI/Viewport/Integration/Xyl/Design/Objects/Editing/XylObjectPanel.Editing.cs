using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
namespace XuanYu.Editor.UI;
internal sealed partial class XylObjectPanel
{
    private Action? _commitField; private Func<bool>? _fieldPending;
    private TextBox Field(Guid id, Guid? property, string field, Func<string> current, Action<string> apply, bool bold = false, bool inspector = false, Action<Action>? bindCommit = null)
    {
        var box = new TextBox { Text = current(), MinWidth = 0, FontWeight = bold ? FontWeight.SemiBold : FontWeight.Normal };
        if (!inspector)
        {
            box.Padding = new Thickness(4, 0); box.BorderThickness = EditorControlStyles.BorderThicknessNone;
            box.Background = Brushes.Transparent;
            foreach (var key in new[] { "TextControlBackground", "TextControlBackgroundPointerOver", "TextControlBackgroundFocused" }) box.Resources[key] = Brushes.Transparent;
        }
        void Commit()
        {
            if (_rendering) return;
            var text = box.Text ?? "";
            if (text == current()) return;
            RequireObjectClean(); RequireEditable(id); apply(text);
            ObjectChanged(id, field == "name" && property is null); box.Text = current();
            if (inspector) { RenderRows(); _commitField = Commit; _fieldPending = () => (box.Text ?? "") != current(); }
            else Inspect();
            LocateObjectField(id, property, field); _status("对象数据已更新。");
        }
        bindCommit?.Invoke(Commit);
        box.GotFocus += (_, _) =>
        { Select(id, property, field); _commitField = Commit; _fieldPending = () => (box.Text ?? "") != current(); };
        box.AddHandler(PointerPressedEvent, (_, _) => Select(id, property, field), RoutingStrategies.Tunnel);
        box.LostFocus += (_, _) =>
        {
            if (_rendering) return;
            Run(Commit);
            if (_commitField == (Action)Commit && box.Text == current())
            { _commitField = null; _fieldPending = null; }
        };
        box.AddHandler(KeyDownEvent, (_, e) =>
        {
            if (!e.Handled && box.Text == current() && (MatchesShortcut("edit.undo", e) || IsRedoShortcut(e)))
            { e.Handled = true; Run(() => ObjectHistory(IsRedoShortcut(e))); }
            else if (e.Key == Key.Enter) { Run(Commit); e.Handled = true; }
            else if (e.Key == Key.Escape) { box.Text = current(); e.Handled = true; }
        }, RoutingStrategies.Tunnel);
        return box;
    }
    private void AddProperty() => AddProperty(_selected ?? throw new InvalidOperationException("请先选择对象。"));
    private void AddProperty(Guid id)
    {
        RequireObjectClean();
        RequireEditable(id);
        Guid property = _objects.AddProperty(id); _expanded.Add(id);
        _search.Text = ""; RenderRows(); Select(id, property); SyncObjectSource(); SaveEditedObject(id); RefreshAssetSummary(); _status("已添加属性。");
    }
    private void RemoveSelected()
    {
        RequireObjectClean();
        Guid id = _selected ?? throw new InvalidOperationException("请先选择对象或属性。");
        bool unloading = _property is null;
        if (!unloading) RequireEditable(id);
        if (unloading && _assets?.IsLinked(id) == true && _assets.IsSaved(_objects.Get(id)) == false)
        {
            _assetCommands!.ShowPrompt("移出对象", "对象有未保存修改。移出将丢弃修改，磁盘文件不变。", null,
                "移出", () => RemoveSelectedCore(id, null), this, dangerous: true);
            return;
        }
        RemoveSelectedCore(id, _property);
    }
    private void RemoveSelectedCore(Guid id, Guid? key)
    {
        bool unloading = key is null;
        _rendering = true;
        try
        {
            if (key is { } property) { _objects.RemoveProperty(id, property); _property = null; }
            else
            {
                if (_assets is { } assets && assets.IsLinked(id)) assets.Unload(id); else _objects.RemoveObject(id);
                _expanded.Remove(id); _selected = _objects.Objects.FirstOrDefault()?.Id;
            }
            _inspector.Children.Clear(); _rows.Children.Clear();
        }
        finally { _rendering = false; }
        RenderRows(); Inspect(); SyncObjectSource(); PersistWorkspace();
        if (!unloading) { SaveEditedObject(id); RefreshAssetSummary(); } _status(unloading ? "已移出工作台，磁盘资产保持不变。" : "已删除选中属性。");
    }
    private void Toggle(Guid id)
    {
        if (!_expanded.Add(id)) _expanded.Remove(id);
        RenderRows(); PersistWorkspace();
    }
    private void ExpandAll(bool expand)
    {
        _expanded.Clear();
        if (expand) foreach (var obj in _objects.Objects) _expanded.Add(obj.Id);
        if (!expand && _selected is { } id) Select(id, null);
        RenderRows(); PersistWorkspace();
    }
}