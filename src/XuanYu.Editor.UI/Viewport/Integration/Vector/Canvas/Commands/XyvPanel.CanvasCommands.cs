using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private void WireCanvasEditing()
    {
        _canvas.GetEditSource = () =>
        {
            if (!SourceDirty) return _document;
            RefreshSourcePreview();
            if (!SourceDirty) return _document;
            _status.Text = "XYV · 请先修复或放弃无效 SVG 源码。";
            return null;
        };
        _canvas.SelectionChanged += _layers.Select;
        _canvas.ObjectSelectionStarted += () => { if (_animationMode) PauseAnimation(); };
        _canvas.ObjectsSelected += indices => Run(() =>
        {
            var tree = _document.Tree;
            _layers.SelectIds(indices.Select(i => tree[i].Id));
        });
        _canvas.ConvertPathRequested += () => Run(ConvertSelectedPath);
        _canvas.DeleteObjectRequested += () => Run(DeleteSelected);
        _canvas.EditCommitted += (preview, index) => Run(() =>
        {
            PrepareEdit();
            var ids = _layers.SelectedIndices.Count>1 && _layers.SelectedIndices.Contains(index) && preview.Layers.Count==_document.Layers.Count
                ? _layers.SelectedIds : Array.Empty<Guid>();
            if(preview.Layers.Count>_document.Layers.Count) _inspectorHasSelection=false;
            _document.ApplyPreview(preview); Refresh(index);
            if(ids.Length>1) _layers.SelectIds(ids);
        });
        _canvas.ToolChanged += PaintTools;
        _canvas.EditError += message => _status.Text = $"XYV：{message}";
    }

    private void ConvertSelectedPath()
    {
        Selected(i => { _document.ConvertToPath(i); return i; });
        _canvas.SetTool(XyvTool.Nodes); _canvas.Focus();
    }

    private void InsertShape(XyvTool tool)
    {
        PrepareEdit();
        var draft = _canvas.CreateCenteredShape(_document, tool);
        _document.ApplyPreview(draft); _inspectorHasSelection=false; Refresh(_document.Layers.Count - 1);
        _canvas.SetTool(XyvTool.Select); _canvas.Focus();
    }
}