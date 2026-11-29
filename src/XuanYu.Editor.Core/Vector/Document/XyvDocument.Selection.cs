namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    public void DeleteLayersById(IEnumerable<Guid> ids)
    {
        var requested = ids.Distinct().ToArray();
        if (requested.Length == 0) return;
        var lookup = Tree.Where(item => item.Id != Guid.Empty).ToDictionary(item => item.Id, item => item.Index);
        var indices = requested.Select(id => lookup.GetValueOrDefault(id, -1)).ToArray();
        if (indices.Any(i => i < 0))
            throw new InvalidOperationException("图层已变化，请重新选择后删除。");
        DeleteLayers(indices);
    }
}