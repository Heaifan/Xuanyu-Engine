using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel
{
    private Action? _commitField;
    private Func<bool>? _fieldPending;
    private TextBox Field(Guid id, Guid? property, string field, Func<string> current, Action<string> apply, bool bold = false)
    {
        var box = new TextBox { Text = current(), MinWidth = 0, Padding = new Thickness(4, 0),
            BorderThickness = new Thickness(0), Background = Brushes.Transparent,
            FontWeight = bold ? FontWeight.SemiBold : FontWeight.Normal };
        box.Resources["TextControlBackground"] = Brushes.Transparent;
        box.Resources["TextControlBackgroundPointerOver"] = Brushes.Transparent;
        box.Resources["TextControlBackgroundFocused"] = Brushes.Transparent;
        void Commit()
        {
            if (_rendering) return;
            try
            {
                var text = box.Text ?? "";
                if (text == current()) return;
                RequireObjectClean(); apply(text); box.Text = current(); ObjectChanged(); LocateObjectField(id, property, field); _status("对象数据已更新。");
            }
            catch (Exception error) { box.Text = current(); _status(error.Message); }
        }
        box.GotFocus += (_, _) =>
        { Select(id, property, field); _commitField = Commit; _fieldPending = () => (box.Text ?? "") != current(); };
        box.AddHandler(PointerPressedEvent, (_, _) => Select(id, property, field), RoutingStrategies.Tunnel);
        box.LostFocus += (_, _) =>
        { if (_commitField == (Action)Commit) { _commitField = null; _fieldPending = null; } Commit(); };
        box.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { Commit(); e.Handled = true; }
            else if (e.Key == Key.Escape) { box.Text = current(); e.Handled = true; }
        };
        return box;
    }
    private void AddObject()
    {
        RequireObjectClean();
        Guid id = _objects.AddObject(); _expanded.Add(id);
        _search.Text = ""; RenderRows(); Select(id, null); SyncObjectSource(); _status("已新建对象。");
    }
    private void AddProperty()
    {
        RequireObjectClean();
        Guid id = _selected ?? throw new InvalidOperationException("请先选择对象。");
        Guid property = _objects.AddProperty(id); _expanded.Add(id);
        _search.Text = ""; RenderRows(); Select(id, property); SyncObjectSource(); _status("已添加属性。");
    }
    private void RemoveSelected()
    {
        RequireObjectClean();
        Guid id = _selected ?? throw new InvalidOperationException("请先选择对象或属性。");
        bool unloading = _property is null;
        if (unloading && _assets?.IsLinked(id) == true && _assets.IsSaved(_objects.Get(id)) == false)
        {
            _assetCommands!.ShowPrompt("移出对象", "对象有未保存修改。移出将丢弃修改，磁盘文件不变。", null,
                "移出", () => RemoveSelectedCore(id, null), this);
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
                _expanded.Remove(id); _selected = null;
            }
            _inspector.Children.Clear(); _rows.Children.Clear();
        }
        finally { _rendering = false; }
        RenderRows(); Inspect(); SyncObjectSource(); PersistWorkspace(); _status(unloading ? "已移出工作台，磁盘资产保持不变。" : "已删除选中属性，请保存所属对象。");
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