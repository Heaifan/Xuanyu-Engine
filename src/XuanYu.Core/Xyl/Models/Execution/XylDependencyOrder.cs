namespace XuanYu.Core.Xyl;

internal static class XylDependencyOrder
{
    internal static T[] Sort<TKey, T>(IReadOnlyDictionary<TKey, T> nodes,
        Func<T, IEnumerable<TKey>> dependencies, Func<T, string> cycleMessage) where TKey : notnull
    {
        var ordered = new List<T>(nodes.Count);
        var visiting = new HashSet<TKey>();
        var done = new HashSet<TKey>();
        foreach (var key in nodes.Keys) Visit(key);
        return ordered.ToArray();

        void Visit(TKey key)
        {
            if (done.Contains(key)) return;
            var node = nodes[key];
            if (!visiting.Add(key)) throw new XylModelException(cycleMessage(node));
            foreach (var dependency in dependencies(node)) Visit(dependency);
            visiting.Remove(key);
            done.Add(key);
            ordered.Add(node);
        }
    }
}