using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private PointerPressedEventArgs? _dragPress;
    private ProjectFileNode? _dragNode;
    private Point _dragOrigin;
    private string? _dragToken;
    private ProjectResources? _dragResources;

    private void BindResourceHeader(Control header, ProjectFileNode node)
    {
        header.PointerPressed += (_, e) =>
        {
            var point = e.GetCurrentPoint(header);
            if (point.Properties.IsRightButtonPressed)
            {
                if (_nodes.TryGetValue(node.Path, out var item) && !item.IsSelected) SelectResource(node, false);
                return;
            }
            _dragPress = null; _dragNode = null;
            if (!point.Properties.IsLeftButtonPressed || ReferenceEquals(node, Snapshot) ||
                node.Kind == ProjectResourceKind.ProjectManifest) return;
            _dragPress = e; _dragNode = node; _dragOrigin = e.GetPosition(_projectTree);
        };
        if (!node.IsDirectory) return;
        header.Tapped += (_, e) => ExpandFolderHeader(node, e);
        header.DoubleTapped += (_, e) =>
        {
            ExpandFolderHeader(node, e);
            e.Handled = true; // 原生双击会反转展开状态；目录名称应保持展开。
        };
        DragDrop.SetAllowDrop(header, true);
        DragDrop.AddDragOverHandler(header, (_, e) =>
        {
            e.DragEffects = CanDrop(node, e) ? DragDropEffects.Move : DragDropEffects.None;
            e.Handled = true;
        });
        DragDrop.AddDropHandler(header, (_, e) =>
        {
            e.Handled = true; e.DragEffects = DragDropEffects.None;
            if (!CanDrop(node, e)) return;
            var resources = _dragResources!; var source = _dragNode!;
            try
            {
                ApplyFileOperation(resources, () => resources.Move(source.Path, node.Path));
                e.DragEffects = DragDropEffects.Move;
            }
            catch (Exception error)
            { _status.Text = error.Message; _wb.Log.Write($"[XYA/移动] {error.Message}"); }
        });
    }

    private void ExpandFolderHeader(ProjectFileNode node, TappedEventArgs e)
    {
        if ((e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Shift | KeyModifiers.Meta)) != 0 ||
            _dragToken is not null) return;
        if (_nodes.TryGetValue(node.Path, out var item) && item.Items.Count > 0)
            SetBranchExpansion(item, true);
    }

    private bool CanDrop(ProjectFileNode node, DragEventArgs e) => !_wb.IsSimulating &&
        _dragToken is not null && ReferenceEquals(_dragResources, Context.Resources) &&
        _dragNode is { } source && source.Path != node.Path && !IsChildPath(source.Path, node.Path) &&
        Path.GetRelativePath(node.Path, Path.GetDirectoryName(source.Path)!) != "." &&
        e.DataTransfer.TryGetText() == _dragToken;

    private async void ResourcePointerMoved(object? sender, PointerEventArgs e)
    {
        if (_dragPress is not { } press || _dragNode is null || _dragToken is not null) return;
        if (!e.GetCurrentPoint(_projectTree).Properties.IsLeftButtonPressed || _wb.IsSimulating)
        { _dragPress = null; _dragNode = null; return; }
        var position = e.GetPosition(_projectTree);
        if (Math.Abs(position.X - _dragOrigin.X) < 6 && Math.Abs(position.Y - _dragOrigin.Y) < 6) return;
        _dragPress = null; _dragResources = Context.Resources;
        _dragToken = Guid.NewGuid().ToString("N");
        var data = new DataTransfer(); data.Add(DataTransferItem.CreateText(_dragToken));
        try { await DragDrop.DoDragDropAsync(press, data, DragDropEffects.Move); }
        catch (Exception error) { _wb.Log.Write($"[XYA/拖拽] {error.Message}"); }
        finally { _dragNode = null; _dragToken = null; _dragResources = null; }
    }
}