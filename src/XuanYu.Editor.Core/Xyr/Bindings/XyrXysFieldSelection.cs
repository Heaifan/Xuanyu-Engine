using XuanYu.Runtime;
using XuanYu.World;
using XuanYu.World.Xys;

namespace XuanYu.Editor.Xyr;

public static class XyrXysFieldSelection
{
    public static IReadOnlyList<XysComponent> Components(WorldScene world, Guid entity,
        IReadOnlyDictionary<string, XysComponent> catalog) => world.GetXysComponents(entity)
            .Where(c => catalog.ContainsKey(c.Schema.Id)).ToArray();

    public static IReadOnlyList<XysField> Fields(XysComponent scene,
        IReadOnlyDictionary<string, XysComponent> catalog) => catalog[scene.Schema.Id].Fields.Values.Where(f =>
            XyrXysValueBinding.IsSupported(f) && scene.Fields.TryGetValue(f.Id, out var live) &&
            live.Type.ValueType == f.Type.ValueType).ToArray();
}