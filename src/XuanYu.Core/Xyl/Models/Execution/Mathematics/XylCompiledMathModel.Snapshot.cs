namespace XuanYu.Core.Xyl;

public sealed partial class XylCompiledMathModel
{
    internal IReadOnlyDictionary<Guid, IXylExecutableModel> SnapshotReferences() => Definition.References
        .GroupBy(reference => reference.Value)
        .ToDictionary(group => group.Key, group => _models[group.First().Key]);
}