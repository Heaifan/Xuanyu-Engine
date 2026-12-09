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
    internal string? GraphicDragPath(IDataTransfer data) => _graphicsBrowserEnabled && _dragToken is not null &&
        ReferenceEquals(_dragResources, Context.Resources) && _dragNode is { Kind: ProjectResourceKind.Vector } node &&
        _dragResources!.Graphics.Contains(node.Path) && data.TryGetText() == _dragToken ? node.Path : null;
    internal string? MathModelDragPath(IDataTransfer data) => _dragToken is not null &&
        ReferenceEquals(_dragResources, Context.Resources) && _dragNode is { } node &&
        ProjectResourceTypes.IsXylModel(node.Kind) && data.TryGetText() == _dragToken ? node.Path : null;
    internal string? ExperimentObjectDragPath(IDataTransfer data) => _dragToken is not null &&
        ReferenceEquals(_dragResources, Context.Resources) && _dragNode is { } node &&
        IsExperimentObject(node) && data.TryGetText() == _dragToken ? node.Path : null;
    private static bool IsExperimentObject(ProjectFileNode node) => !node.IsDirectory && Path.GetExtension(node.Path).Equals(".xylobj", StringComparison.OrdinalIgnoreCase);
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
            if (!CanManageFiles && (!_graphicsBrowserEnabled || node.Kind != ProjectResourceKind.Vector) &&
                !ProjectResourceTypes.IsXylModel(node.Kind) && !IsExperimentObject(node)) return;
            _dragPress = e; _dragNode = node; _dragOrigin = e.GetPosition(_projectTree);
        };
        if (!node.IsDirectory) return;
        header.Tapped += (_, e) => ExpandFolderHeader(node, e);
        header.DoubleTapped += (_, e) =>
        {
            ExpandFolderHeader(node, e);
            e.Handled = true;
        };
        DragDrop.SetAllowDrop(header, true);
        DragDrop.AddDragOverHandler(header, (_, e) =>
        {
            if (e.DataTransfer.Formats.Contains(DataFormat.File)) return;
            e.DragEffects = CanDrop(node, e) ? DragDropEffects.Move : DragDropEffects.None;
            e.Handled = true;
        });
        DragDrop.AddDropHandler(header, (_, e) =>
        {
            if (e.DataTransfer.Formats.Contains(DataFormat.File)) return;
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
    private bool CanDrop(ProjectFileNode node, DragEventArgs e) => CanManageFiles && !_wb.IsSimulating &&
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
        var effects = ProjectResourceTypes.IsXylModel(_dragNode.Kind) || IsExperimentObject(_dragNode)
            ? DragDropEffects.Copy | (CanManageFiles ? DragDropEffects.Move : DragDropEffects.None)
            : _graphicsBrowserEnabled && _dragNode.Kind == ProjectResourceKind.Vector ? DragDropEffects.Copy | DragDropEffects.Move : DragDropEffects.Move;
        try { await DragDrop.DoDragDropAsync(press, data, effects); }
        catch (Exception error) { _wb.Log.Write($"[XYA/拖拽] {error.Message}"); }
        finally { _dragNode = null; _dragToken = null; _dragResources = null; }
    }
}