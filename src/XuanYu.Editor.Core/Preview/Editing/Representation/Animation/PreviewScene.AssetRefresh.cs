using XuanYu.Render;
using XuanYu.Runtime;

namespace XuanYu.Editor.Preview;

public sealed partial class PreviewScene
{
    public IReadOnlyList<string> RefreshManagedSymbols()
    {
        var errors = new List<string>();
        var current = new Dictionary<string, RenderMesh>();
        foreach (var item in _objects)
        {
            var old = _bridge.GetResource(item.Id, EntityRepresentationKind.Symbol);
            if (old is null || ManagedId(old.AssetId) is null) continue;
            if (!current.TryGetValue(old.AssetId,out var mesh))
            {
                try { mesh = SvgAssets.Resolve(RegisterSymbolAsset(CurrentSymbolAsset(old.AssetId).SourcePath).Id); }
                catch (Exception error) when (error is IOException or InvalidDataException or InvalidOperationException or NotSupportedException)
                { errors.Add(error.Message); mesh = old; }
                current.Add(old.AssetId,mesh);
            }
            if (ReferenceEquals(old,mesh)) continue;
            _bridge.BindRepresentation(item.Id,EntityRepresentationKind.Symbol,mesh);
            if (_animationStates.TryGetValue(item.Id,out var state))
                _animationStates[item.Id] = (mesh.AssetId,state.Settings,state.Started);
        }
        Publish(content: false);
        return errors;
    }
}