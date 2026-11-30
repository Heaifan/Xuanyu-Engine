using System.Xml.Linq;
using Avalonia;
using Avalonia.Media;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvTimelineView
{
    private XyvTimelineTree? _tree;
    private XyvNativeScene? _treeDrawing;
    private Dictionary<int, IBrush?> _resourceTiles = [];
    private IReadOnlyList<XyvTimelineRow> _rows = [];
    private readonly HashSet<string> _collapsed = [];
    private string _search = "";
    public void SetSearch(string text) { _search = text; if (_tree is not null) RebuildRows(); }

    private void BindTree(XyvDocument document, XyvPlayback playback, bool reset)
    {
        _tree = new(document, playback); _treeDrawing = document.Visual as XyvNativeScene;
        var root = XElement.Parse(document.Svg);
        _resourceTiles = playback.Channels.Where(c => document.Animations[c.SourceIndex].TargetLayerId is null)
            .ToDictionary(c => c.SourceIndex, c => XyvResourcePreview.Gradient(root, document.Animations[c.SourceIndex]));
        if (reset) _collapsed.Clear();
        RebuildRows();
    }
    private void RebuildRows()
    {
        _rows = _tree!.VisibleRows(_collapsed, _search).Where(r => r.Channels.Any(TrackListed)).ToArray();
        MinHeight = Header + Lane * Math.Max(1, _rows.Count); InvalidateVisual();
    }
    private void RevealSelected()
    {
        foreach (var row in _tree!.VisibleRows(new HashSet<string>()).Where(r => r.IsGroup))
            if (row.Channels.Contains(_selected) || row.Channels.Any(_nameSelection.Contains) || _keys.Any(k => row.Channels.Contains(k.Row))) _collapsed.Remove(row.Id);
        RebuildRows();
    }
    private void ToggleGroup(XyvTimelineRow row)
    {
        if (_collapsed.Add(row.Id))
        {
            _keys.RemoveWhere(k => row.Channels.Contains(k.Row));
            _nameSelection.RemoveWhere(row.Channels.Contains);
            if (row.Channels.Contains(_selected)) _selected = _nameSelection.FirstOrDefault(-1);
        }
        else _collapsed.Remove(row.Id);
        RebuildRows(); NotifySelection();
    }
    private void DrawName(DrawingContext context, XyvTimelineRow row, double y)
    {
        double left = 8 + Math.Min(10, row.Depth) * 9;
        if (row.IsGroup)
        {
            DrawChevron(context, left + 6, y + Lane / 2, _collapsed.Contains(row.Id));
            var rect = new Rect(left + 14, y + (Lane - 22) / 2, 22, 22);
            XyvPreviewTile.Draw(context, rect, row.LayerIndex >= 0 ? _treeDrawing : null, row.LayerIndex, row.LayerIndex >= 0 ? "g" : _channels[row.Channels[0]].Attribute,
                resource: _resourceTiles.GetValueOrDefault(_channels[row.Channels[0]].SourceIndex));
            DrawRowLabel(context, row.Label, left + 41, y, true);
        }
        else DrawRowLabel(context, $"{_channels[row.ChannelIndex].SourceIndex + 1:D2} · {XyvAnimationPropertyLabel.Format(row.Label)}", left + 18, y, false);
    }
    private static void DrawChevron(DrawingContext context, double x, double y, bool collapsed)
    {
        var pen = new Pen(EditorTheme.TextSub, 1.3);
        var a = collapsed ? new Point(x - 2, y - 4) : new Point(x - 4, y - 2);
        var b = collapsed ? new Point(x + 2, y) : new Point(x, y + 2);
        var c = collapsed ? new Point(x - 2, y + 4) : new Point(x + 4, y - 2);
        context.DrawLine(pen, a, b); context.DrawLine(pen, b, c);
    }
    private static void DrawRowLabel(DrawingContext context, string label, double x, double y, bool group)
    {
        var text = MakeText(label, group ? 13 : 12, group);
        context.DrawText(text, new Point(x, y + (Lane - text.Height) / 2));
    }
    private void DrawSummary(DrawingContext context, XyvTimelineRow row, int visible)
    {
        double y = Y(visible);
        foreach (double time in row.Channels.Where(TrackVisible).SelectMany(i => _channels[i].KeySeconds).Distinct())
            DrawDiamond(context, X(time), y, SummaryRadius, SummaryFill);
    }
}