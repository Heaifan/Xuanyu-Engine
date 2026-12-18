using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private bool _syncSelection, _bindingLayers;
    private void LayerSelectionChanged(int index)
    {
        _canvas.SetObjectSelection(index, _layers.SelectedIndices);
        RefreshPaint(index); ExpandInspector(index); RefreshInspectorHeader(index);
        if (_bindingLayers || _syncSelection) return;
        NavigateSource(index);
        if (_animationMode && _playback is not null) SyncChannelsFromLayers();
        else ApplyLayerFocus();
    }
    private void SyncChannelsFromLayers()
    {
        if (_playback is not { } playback) return;
        _syncSelection = true;
        try
        {
            var sources = XyvLayerChannelSelection.Sources(_document, playback, _layers.SelectedIds);
            if (sources.Length > 0 && !string.IsNullOrWhiteSpace(_channelSearch.Text)) _channelSearch.Text = "";
            _animationTracks.SelectSources(sources);
        }
        finally { _syncSelection = false; }
        ApplyLayerFocus(); ScrollToChannel();
    }
    private void ChannelSelectionChanged(int source, int key)
    {
        if (!_syncSelection)
        {
            _syncSelection = true;
            try
            {
                var sources = _animationTracks.SelectedSources;
                var ids = XyvLayerChannelSelection.Layers(_document, sources.OrderBy(i => i == source ? 0 : 1));
                if (source >= 0) ShowAnimationLayers(true);
                _layers.SelectIds(ids);
            }
            finally { _syncSelection = false; }
        }
        SyncCurveSelection(source); ApplyAnimationFocus(); SelectAnimationSource(source, key);
        ScrollToChannel();
    }
    private void ScrollToChannel()
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (_timelineScroll is not ScrollViewer scroll || _animationTracks.SelectedRowTop is not { } top) return;
            double y = scroll.Offset.Y;
            if (top < y + _animationTracks.HeaderHeight) y = top - _animationTracks.HeaderHeight;
            else if (top + _animationTracks.RowHeight > y + scroll.Viewport.Height) y = top + _animationTracks.RowHeight - scroll.Viewport.Height;
            scroll.Offset = new Vector(0, Math.Clamp(y, 0, Math.Max(0, scroll.Extent.Height - scroll.Viewport.Height)));
        }, DispatcherPriority.Loaded);
    }
}