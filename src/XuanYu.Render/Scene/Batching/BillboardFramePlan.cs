namespace XuanYu.Render;

// 输入数组由帧计划拥有；发布后不再修改。
public sealed class BillboardFramePlan
{
    private RenderDraw[]? _draws;
    private bool _enabled;
    private BillboardBatch[] _batches = [];
    public int InstancedCount { get; private set; }
    public bool HasInstances => InstancedCount != 0;

    public IReadOnlyList<BillboardBatch> Get(RenderDraw[] sorted, bool enabled)
    {
        if (ReferenceEquals(sorted, _draws) && enabled == _enabled) return _batches;
        _draws = sorted; _enabled = enabled;
        _batches = BillboardBatchPlanner.Plan(sorted, enabled).ToArray();
        InstancedCount = _batches.Where(b => b.Instanced).Sum(b => b.Count);
        return _batches;
    }
}