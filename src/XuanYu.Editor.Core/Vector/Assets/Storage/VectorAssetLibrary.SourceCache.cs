using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed partial class VectorAssetLibrary
{
    private sealed record SourceEntry(string Path, long Length, DateTime Stamp, XElement Root);
    private readonly Dictionary<Guid, SourceEntry> _sourceCache = [];
    public long SourceParseCount { get; private set; }
    public long SourceCacheHitCount { get; private set; }

    internal XElement ReadSource(Guid id, string path)
    {
        var info = new FileInfo(path);
        if (_sourceCache.TryGetValue(id, out var entry) && entry.Path == path &&
            entry.Length == info.Length && entry.Stamp == info.LastWriteTimeUtc)
        {
            SourceCacheHitCount++;
            return new XElement(entry.Root);
        }
        var root = XyvDocument.ReadAssetRoot(path);
        _sourceCache[id] = new(path, info.Length, info.LastWriteTimeUtc, root);
        SourceParseCount++;
        return new XElement(root);
    }

    private void ForgetSource(Guid id) => _sourceCache.Remove(id);
}