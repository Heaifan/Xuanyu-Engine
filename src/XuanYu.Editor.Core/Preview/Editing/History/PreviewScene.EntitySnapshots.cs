using XuanYu.Render;
using XuanYu.Runtime;
using XuanYu.World;

namespace XuanYu.Editor.Preview;

public sealed partial class PreviewScene
{
    private sealed record EntityEditSnapshot(Guid Id, string Name, WorldScene.EntitySnapshot Data,
        RenderMesh? Mesh, RepresentationSnapshot Representation, RenderMesh? Point, RenderMesh? Proxy,
        Guid? Parent, Guid[] Children);

    private EntityEditSnapshot[] CaptureEntityEdits(IEnumerable<Guid> ids) => ids.Select(id =>
    {
        var item = _objects.First(o => o.Id == id);
        return new EntityEditSnapshot(id, item.Name, World.CaptureEntity(id), item.Mesh,
            _bridge.CaptureRepresentation(id), _bridge.GetResource(id, EntityRepresentationKind.Point),
            _bridge.GetResource(id, EntityRepresentationKind.Proxy), World.GetOrganizationParent(id),
            World.GetOrganizationChildren(id).ToArray());
    }).ToArray();

    private void RestoreEntityEdits(EntityEditSnapshot[] snapshots, Guid? selection)
    {
        foreach (var s in snapshots)
        {
            World.RestoreEntity(s.Id, s.Name, s.Data);
            if (s.Mesh is { } mesh) _bridge.Bind(s.Id, mesh);
            if (s.Point is { } point) _bridge.BindRepresentation(s.Id, EntityRepresentationKind.Point, point);
            if (s.Proxy is { } proxy) _bridge.BindRepresentation(s.Id, EntityRepresentationKind.Proxy, proxy);
            _bridge.RestoreRepresentation(s.Id, s.Representation);
            _objects.Add(new PreviewObject(World, s.Id, s.Mesh));
        }
        foreach (var s in snapshots)
        {
            World.SetOrganizationParent(s.Id, s.Parent);
            foreach (Guid child in s.Children) World.SetOrganizationParent(child, s.Id);
        }
        SelectedId = selection;
        OrganizationChanged?.Invoke();
    }

    private void RemoveEntityEdits(EntityEditSnapshot[] snapshots, Guid? selection)
    {
        SelectedId = selection;
        foreach (var s in snapshots)
        {
            World.Delete(s.Id);
            _bridge.Unbind(s.Id);
            _objects.Remove(_objects.First(o => o.Id == s.Id));
        }
        OrganizationChanged?.Invoke();
    }

    private Guid[] EntityEditScope(Guid id, bool recursive)
    {
        if (World.Find(id) is null) return [];
        if (!recursive) return [id];
        var ids = new List<Guid> { id };
        for (int i = 0; i < ids.Count; i++) ids.AddRange(World.GetOrganizationChildren(ids[i]));
        return ids.ToArray();
    }
}