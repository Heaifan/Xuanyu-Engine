namespace XuanYu.Core.Xyl;

public sealed partial class XylCompiledCompositeModel
{
    internal IReadOnlyDictionary<Guid, IXylExecutableModel> SnapshotReferences() => _steps
        .Where(step => step.Definition.InlineFormula is null)
        .GroupBy(step => step.Definition.ModelId)
        .ToDictionary(group => group.Key, group => group.First().Model);
}