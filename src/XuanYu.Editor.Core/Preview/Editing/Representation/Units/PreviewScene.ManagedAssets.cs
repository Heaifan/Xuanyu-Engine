using System.Xml.Linq;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyv;
using XuanYu.Render;

namespace XuanYu.Editor.Preview;

public sealed partial class PreviewScene
{
    private VectorAssetLibrary _managedAssets;
    private readonly Dictionary<string, Guid> _managedIds = [];
    public VectorAssetLibrary ManagedAssetLibrary => _managedAssets;
    private ProjectResources? _projectAssets;
    internal void BindProjectAssets(ProjectResources? resources)
    {
        _projectAssets = resources;
        _managedAssets = resources?.Graphics ?? VectorAssetLibrary.ForProject(Environment.CurrentDirectory);
        UnitIcons.BindLibrary(_managedAssets, resources is not null);
    }
    public RenderMesh ResolveSymbolPreview(string path) => SvgAssets.Resolve(RegisterSymbolAsset(path).Id);
    private SvgAssetEntry RegisterSymbolAsset(string path)
    {
        if (!_managedAssets.Contains(path)) return SvgAssets.Register(path);
        var id = _managedAssets.GetOrCreateId(path);
        using var resolved = _managedAssets.OpenResolved(path);
        var root = XElement.Load(resolved);
        bool animated = root.Descendants().Any(XyvSvgAnimationReader.IsAnimation);
        var frame = XyvDocument.MaterializeInstanceClips(XyvSvgAnimationReader.BaseFrame(root));
        using var bytes = new MemoryStream(); frame.Save(bytes);
        var entry = SvgAssets.RegisterManaged(path, id, bytes.ToArray(), animated ? resolved.ToArray() : null);
        if (animated && !_animationClips.ContainsKey(entry.Id)) RegisterAnimation(entry.Id, root);
        _managedIds[entry.Id] = id; return entry;
    }
    public bool UsesManagedAsset(Guid id) => _objects.Any(o => _bridge.GetResource(o.Id, XuanYu.Runtime.EntityRepresentationKind.Symbol) is { } mesh && ManagedId(mesh.AssetId)==id);
    private Guid? ManagedId(string meshId) => _managedIds.TryGetValue(meshId, out var id) ? id : null;
    private SvgAssetEntry CurrentSymbolAsset(string meshId)
    {
        var entry = SvgAssets.Get(meshId);
        if (ManagedId(meshId) is not { } id) return entry;
        if (_managedAssets.HasIdentity(entry.SourcePath, id)) return entry;
        string? path = _managedAssets.Find(id);
        return path is null ? entry with { SourcePath = Path.Combine(_managedAssets.DirectoryPath, id + ".missing.svg") } :
            entry with { SourcePath = path, Name = Path.GetFileNameWithoutExtension(path) };
    }
}