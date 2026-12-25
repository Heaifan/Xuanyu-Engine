using Avalonia.Controls;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly Button _sourceEditToggle = new() { Content = "高亮浏览" };
    private bool _editingSource = true;

    private void ToggleSourceEdit()
    {
        if (_editingSource) { PrepareSourceEdit(); SyncSource(); }
        _editingSource = !_editingSource;
        _source.IsReadOnly = !_editingSource;
        RefreshSourceEditIcon();
        if (_animationMode && _animationTracks.SelectedChannel is { } channel) NavigateAnimationSource(channel.SourceIndex);
        else NavigateSource(_layers.SelectedIndex);
        _source.Focus();
    }

    private void NavigateSource(int index)
    {
        if (!_sourceOpen || _committingSource || (_editingSource && _source.IsKeyboardFocusWithin) || SourceDirty) return;
        if (index < 0 || _layers.SelectedId == Guid.Empty) { _source.Select(_source.CaretOffset, 0); return; }
        try
        {
            if (!XyvSourceIndex.Lines(_source.Text ?? "", _document.Tree).TryGetValue(_layers.SelectedId, out int line)) return;
            var span = _source.Document.GetLineByNumber(line);
            _source.RevealSelection(span.Offset, span.Length);
        }
        catch (System.Xml.XmlException) { }
    }
}
