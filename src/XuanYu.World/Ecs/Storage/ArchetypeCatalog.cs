namespace XuanYu.World.Ecs;

internal sealed class ArchetypeCatalog
{
    private readonly List<Archetype> _tables = [new Archetype()];
    public Archetype Empty => _tables[0];
    internal IReadOnlyList<Archetype> Tables => _tables;

    internal Archetype AppendSnapshotSchema(Archetype source)
    {
        if (source.ComponentCount == 0) return Empty;
        var table = new Archetype(source.Types.ToArray());
        _tables.Add(table);
        return table;
    }

    public Archetype Transition<T>(Archetype source, bool adding) where T : unmanaged =>
        Transition(source, ComponentType.Of<T>(), adding);

    public Archetype Transition(Archetype source, ComponentType changed, bool adding)
    {
        object key = changed.Key;
        int count = source.ComponentCount + (adding ? 1 : -1);
        foreach (Archetype table in _tables)
        {
            if (table.ComponentCount == count && table.Has(key) == adding &&
                MatchesTransition(source, table, key))
                return table;
        }

        var types = new ComponentType[count];
        int next = 0;
        foreach (ComponentType type in source.Types)
            if (!Equals(type.Key, key)) types[next++] = type;
        if (adding) types[next] = changed;
        var target = new Archetype(types);
        _tables.Add(target);
        return target;
    }

    public IEnumerable<ArchetypeView> Query(ComponentType[] required)
    {
        ArgumentNullException.ThrowIfNull(required);
        foreach (ComponentType type in required)
            ArgumentNullException.ThrowIfNull(type);

        foreach (Archetype table in _tables)
            if (table.Count != 0 && MatchesQuery(table, required))
                yield return new ArchetypeView(table);
    }

    private static bool MatchesTransition(Archetype source, Archetype target, object changed)
    {
        foreach (ComponentType type in source.Types)
            if (!Equals(type.Key, changed) && !target.Has(type.Key)) return false;
        return true;
    }

    private static bool MatchesQuery(Archetype table, ComponentType[] required)
    {
        foreach (ComponentType type in required)
            if (!table.Has(type.Key)) return false;
        return true;
    }
}