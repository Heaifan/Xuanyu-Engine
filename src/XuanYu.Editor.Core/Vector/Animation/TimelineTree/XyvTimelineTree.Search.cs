using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvTimelineTree
{
    private string[] _searchLabels = [];
    private void AddResources(XyvDocument doc, XyvPlayback playback, Dictionary<string, List<int>> fallback)
    {
        if (fallback.Count == 0) return;
        var root = XElement.Parse(doc.Svg);
        var entries = fallback.Select(pair => (pair.Key, pair.Value, Info: Resource(root, pair.Key))).ToArray();
        foreach (var group in entries.GroupBy(e => e.Info.Category))
        {
            int depth = 0;
            if (group.Key is { } category)
            {
                _rows.Add(new("resource:" + category, category, 0, -1, -1,
                    group.SelectMany(e => e.Value).ToArray()));
                depth = 1;
            }
            foreach (var entry in group)
            {
                string id = "path:" + entry.Key;
                _rows.Add(new(id, entry.Info.Label, depth, -1, -1, entry.Value.ToArray()));
                AddChannels(doc, playback, id, depth + 1, -1, entry.Value);
            }
        }
    }
    private static (string? Category, string Label) Resource(XElement root, string path)
    {
        var target = root;
        foreach (string part in path.Split('/', StringSplitOptions.RemoveEmptyEntries))
            target = target.Elements().ElementAt(int.Parse(part, System.Globalization.CultureInfo.InvariantCulture));
        var owner = target.AncestorsAndSelf().FirstOrDefault(e => e.Name.LocalName is
            "linearGradient" or "radialGradient" or "pattern" or "clipPath" or "mask" or "filter");
        string? category = owner?.Name.LocalName switch
        {
            "linearGradient" or "radialGradient" => "渐变资源", "pattern" => "图案资源", "clipPath" => "裁剪资源",
            "mask" => "遮罩资源", "filter" => "滤镜资源",
            _ => target.AncestorsAndSelf().Any(e => e.Name.LocalName == "defs") ? "其他资源" : null
        };
        string name = $"{target.Name.LocalName} {target.ElementsBeforeSelf().Count() + 1}";
        string label = (string?)target.Attribute("id") ?? (category is null ? name :
            $"{(string?)owner?.Attribute("id") ?? owner?.Name.LocalName ?? "资源"} · {name}");
        return (category, label);
    }
    private void BuildSearchLabels(XyvDocument doc, XyvPlayback playback)
    {
        _searchLabels = playback.Channels.Select(c =>
        {
            var info = doc.Animations[c.SourceIndex];
            string property = info.Attributes.GetValueOrDefault("type", c.Attribute);
            string translated = XyvAnimationPropertyLabel.Format(property);
            return $"{c.Target} {info.Attributes.GetValueOrDefault("id", "")} {property} {translated}";
        }).ToArray();
        foreach (var row in _rows.Where(r => r.IsGroup))
            foreach (int i in row.Channels) _searchLabels[i] += " " + row.Label;
    }
    private IReadOnlyList<XyvTimelineRow> SearchRows(string search)
    {
        string text = search.Trim();
        var terms = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var matches = _rows.Where(r => !r.IsGroup && terms.All(term =>
            int.TryParse(term, out int number) ? r.Id.EndsWith(":" + (number - 1), StringComparison.Ordinal) :
            _searchLabels[r.ChannelIndex].Contains(term, StringComparison.OrdinalIgnoreCase))).Select(r => r.ChannelIndex).ToHashSet();
        return _rows.Where(r => r.Channels.Any(matches.Contains))
            .Select(r => r with { Channels = r.Channels.Where(matches.Contains).ToArray() }).ToArray();
    }
}