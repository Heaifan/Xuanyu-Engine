namespace XuanYu.Editor.Xyv;

public static class XyvLayerChannelSelection
{
    public static int[] Sources(XyvDocument document, XyvPlayback playback, IEnumerable<Guid> ids)
    {
        var selected = ids.ToHashSet();
        var tree = document.Tree;
        var included = new HashSet<Guid>();
        foreach (var item in tree)
        {
            for (int i = item.Index; i >= 0; i = tree[i].Parent)
                if (selected.Contains(tree[i].Id)) { included.Add(item.Id); break; }
        }
        return playback.Channels.Where(c => document.Animations[c.SourceIndex].TargetLayerId is { } id && included.Contains(id))
            .Select(c => c.SourceIndex).ToArray();
    }
    public static Guid[] Layers(XyvDocument document, IEnumerable<int> sources)
    {
        var known = document.Tree.Select(t => t.Id).ToHashSet();
        return sources.Select(i => document.Animations[i].TargetLayerId)
            .OfType<Guid>().Where(known.Contains).Distinct().ToArray();
    }
}