using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private void WireGraphName(ContentControl host, TextBlock label, XylMathGraphNode node)
    {
        host.PointerPressed += (_, e) =>
        {
            if (host.Content != label || !e.GetCurrentPoint(host).Properties.IsLeftButtonPressed) return;
            e.Handled = true; FocusGraphNode(node);
            if (e.ClickCount != 2) return;
            if (!SourceReady) { _status("请先完成当前 JSON 或表格编辑。"); return; }
            BeginGraphRename(host, label, node);
        };
    }
    private void BeginGraphRename(ContentControl host, TextBlock label, XylMathGraphNode node)
    {
        var box = new TextBox { Text = node.Name, Height = 24, Width = 76, MinHeight = 0, MinWidth = 0,
            Padding = new Thickness(EditorSpacing.Micro, 0), VerticalContentAlignment = VerticalAlignment.Center };
        host.Content = box;
        Dispatcher.UIThread.Post(() =>
        {
            if (host.Content != box) return;
            box.Focus(); box.SelectionStart = 0; box.SelectionEnd = node.Name.Length;
        }, DispatcherPriority.Loaded);
        box.LostFocus += (_, _) => { if (host.Content == box) host.Content = label; };
        box.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { host.Content = label; e.Handled = true; return; }
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            try
            {
                RequireSource(); string next = box.Text ?? "";
                if (!_session.RenameVariable(node.Name, next)) { host.Content = label; return; }
                ApplyGraphRenames(); Refresh(true);
                var renamed = _graph.Nodes.Single(n => n.Kind == node.Kind && n.Name == next);
                FocusGraphNode(renamed);
            }
            catch (Exception error) { Feedback(error.Message, true); }
        };
    }
    private void ApplyGraphRenames()
    {
        var renames = _session.LastRenames;
        if (renames.Count == 0) return;
        var moved = _positions.Where(p => renames.ContainsKey(p.Key.Name)).ToArray();
        foreach (var pair in moved) _positions.Remove(pair.Key);
        foreach (var pair in moved) _positions[(pair.Key.Kind, renames[pair.Key.Name])] = pair.Value;
        if (_graphSelection is { } selected && renames.TryGetValue(selected.Name, out string? name))
            _graphSelection = (selected.Kind, name);
    }
}