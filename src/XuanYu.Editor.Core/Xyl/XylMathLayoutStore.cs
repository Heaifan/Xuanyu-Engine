using XuanYu.Editor.Xya;

namespace XuanYu.Editor.Xyl;

public static class XylMathLayoutStore
{
    public static XylMathLayoutState? Read(ProjectContext context, Guid assetId) =>
        context.Current?.Manifest.XylWorkspace?.MathLayouts?.GetValueOrDefault(assetId);

    public static void Save(ProjectContext context, Guid assetId, XylMathLayoutState layout)
    {
        // 先由对象工作区建立状态，避免把旧项目的隐式加载语义变成显式空列表。
        var state = context.Current?.Manifest.XylWorkspace ??
            throw new InvalidOperationException("XYL 工作区状态尚未初始化。");
        var layouts = new Dictionary<Guid, XylMathLayoutState>(state.MathLayouts ?? []);
        layouts[assetId] = layout;
        context.SetXylWorkspace(state with { MathLayouts = layouts });
    }

    public static XylMathNodePosition[] Match(XylMathGraph graph, IEnumerable<XylMathNodePosition> positions)
    {
        var keys = graph.Nodes.Select(n => (n.Kind, n.Name)).ToHashSet();
        return positions.Where(p => keys.Contains((p.Kind, p.Name)) &&
            double.IsFinite(p.X) && double.IsFinite(p.Y) && p.X >= 0 && p.Y >= 0)
            .DistinctBy(p => (p.Kind, p.Name)).OrderBy(p => p.Kind)
            .ThenBy(p => p.Name, StringComparer.Ordinal).ToArray();
    }
}