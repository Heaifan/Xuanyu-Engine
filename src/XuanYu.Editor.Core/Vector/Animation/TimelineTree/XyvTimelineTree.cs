namespace XuanYu.Editor.Xyv;

public sealed record XyvTimelineRow(string Id, string Label, int Depth, int LayerIndex,
    int ChannelIndex, IReadOnlyList<int> Channels)
{
    public bool IsGroup => ChannelIndex < 0;
}

public sealed partial class XyvTimelineTree
{
    private readonly List<XyvTimelineRow> _rows = [];
    public XyvTimelineTree(XyvDocument document, XyvPlayback playback)
    {
        var tree = document.Tree;
        var layers = tree.Where(x => x.Id != Guid.Empty).ToDictionary(x => x.Id, x => x.Index);
        var groups = new Dictionary<int, List<int>>();
        var fallback = new Dictionary<string, List<int>>();
        for (int i = 0; i < playback.Channels.Count; i++)
        {
            var info = document.Animations[playback.Channels[i].SourceIndex];
            if (info.TargetLayerId is { } id && layers.TryGetValue(id, out int layer))
            {
                if (!groups.TryGetValue(layer, out var tracks)) groups[layer] = tracks = [];
                tracks.Add(i);
            }
            else
            {
                string path = info.TargetPath!;
                if (!fallback.TryGetValue(path, out var tracks)) fallback[path] = tracks = [];
                tracks.Add(i);
            }
        }
        var descendants = new Dictionary<int, List<int>>();
        foreach (var (index, tracks) in groups)
            for (int parent = index; parent >= 0; parent = tree[parent].Parent)
            {
                if (!descendants.TryGetValue(parent, out var list)) descendants[parent] = list = [];
                list.AddRange(tracks);
            }
        foreach (var item in tree)
        {
            if (!descendants.TryGetValue(item.Index, out var tracks)) continue;
            string id = item.Id.ToString("N");
            _rows.Add(new(id, item.Label, item.Depth, item.Index, -1, tracks.ToArray()));
            if (groups.TryGetValue(item.Index, out var direct))
                AddChannels(document, playback, id, item.Depth + 1, item.Index, direct);
        }
        AddResources(document, playback, fallback);
        BuildSearchLabels(document, playback);
    }

    private void AddChannels(XyvDocument document, XyvPlayback playback, string id, int depth, int layer, List<int> tracks)
    {
        foreach (int i in tracks)
        {
            var c = playback.Channels[i];
            var info = document.Animations[c.SourceIndex];
            string label = info.Attributes.GetValueOrDefault("type", c.Attribute);
            _rows.Add(new(id + ":" + c.SourceIndex, label, depth, layer, i, new[] { i }));
        }
    }

    public IReadOnlyList<XyvTimelineRow> VisibleRows(IReadOnlySet<string> collapsed, string search = "")
    {
        if (!string.IsNullOrWhiteSpace(search)) return SearchRows(search);
        var result = new List<XyvTimelineRow>();
        int hiddenDepth = int.MaxValue;
        foreach (var row in _rows)
        {
            if (row.Depth > hiddenDepth) continue;
            hiddenDepth = int.MaxValue;
            result.Add(row);
            if (row.IsGroup && collapsed.Contains(row.Id)) hiddenDepth = row.Depth;
        }
        return result;
    }
}