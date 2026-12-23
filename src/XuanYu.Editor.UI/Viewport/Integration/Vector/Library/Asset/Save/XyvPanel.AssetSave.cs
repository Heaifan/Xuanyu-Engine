using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    internal void SaveCurrentAsset() => Run(SaveManagedAsset);

    private void SaveBoundPage(XyvDocument document, AssetPageBinding binding)
    {
        string path = _sharedLibrary.Find(binding.Id) ?? throw new InvalidOperationException("原资产已删除，请另存为。");
        var source = binding.Kind is { } kind ? document.WithAssetKind(kind) : document;
        var output = BuildExport(source, VectorExportKind.Original, "0", binding.Range, binding.Padding, binding.Custom);
        _sharedLibrary.Update(path, output);
        _assetPages[document] = binding with { SavedSvg = document.Svg };
        RefreshAssetViews(); _status.Text = $"已保存项目资产：{path}";
    }

    internal void SaveBoundAssets(List<string> issues, Action<string, Action> attempt)
    {
        PrepareSourceEdit();
        foreach (var page in _pages.Items.ToArray())
        {
            var document = page.Document;
            if (IsXysAssetPage(document))
            { issues.Add("XYV：" + page.Name + " 来自 XYS，请使用保存并返回。"); continue; }
            if (!_assetPages.TryGetValue(document, out var binding))
            {
                if (document.CanUndo || document.Layers.Count > 0)
                    issues.Add("XYV：" + page.Name + " 尚未绑定资产，请首次保存。");
                continue;
            }
            if (binding.SavedSvg == document.Svg) continue;
            attempt("XYV：" + page.Name, () =>
            {
                if (ReferenceEquals(document, _document)) RefreshCompositeReferences();
                else if (document.ReferenceIds.Count > 0) document.RefreshReferences(_sharedLibrary, binding.Id);
                SaveBoundPage(document, binding);
            });
        }
    }
}