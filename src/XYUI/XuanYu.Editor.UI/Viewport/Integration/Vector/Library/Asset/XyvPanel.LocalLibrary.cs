using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private VectorAssetLibrary _sharedLibrary => _projectResources?.Graphics ??
        throw new InvalidOperationException("请先打开项目。");
    private SymbolDocumentKind _libraryKind = SymbolDocumentKind.Primitive;
    private readonly WrapPanel _localAssets = new();
    private readonly TextBlock _libraryInfo = new() { FontSize = 11, TextWrapping = TextWrapping.Wrap };
    private sealed record AssetPageBinding(Guid Id, VectorExportRange Range, string Padding, string Custom, SymbolDocumentKind? Kind = null, string? SavedSvg = null);
    private readonly Dictionary<XyvDocument, AssetPageBinding> _assetPages = [];

    private void OpenLibraryAsset(string path)
    {
        PrepareSourceEdit();
        Guid? id = _sharedLibrary.Contains(path) ? _sharedLibrary.GetOrCreateId(path) : null;
        if (id is Guid existing && _pages.Items.FirstOrDefault(page =>
            _assetPages.TryGetValue(page.Document, out var binding) && binding.Id == existing) is { } opened)
        { SwitchPage(opened); return; }
        var document = NewDocument(); ReadLibraryDocument(path, document);
        OpenPage(document, Path.GetFileNameWithoutExtension(path));
        if (id is Guid asset)
        {
            _assetPages[document] = new(asset, VectorExportRange.Canvas, "0", "", SavedSvg: document.Svg);
            _symbolFolders[document] = _sharedLibrary.FolderOf(path);
        }
    }
    private void SaveManagedAsset()
    {
        PrepareSourceEdit();
        if (!_assetPages.TryGetValue(_document, out var binding)) { ShowExport(false, true); return; }
        RefreshCompositeReferences();
        SaveBoundPage(_document, binding);
        CompleteXysAssetEdit(_document, binding.Id);
    }
    private Button AssetTile(string path, double size, Action open)
    {
        var label = new TextBlock { Text = Path.GetFileNameWithoutExtension(path), FontSize = 11,
            TextTrimming = TextTrimming.CharacterEllipsis, TextAlignment = TextAlignment.Center };
        var body = new StackPanel { Spacing = EditorSpacing.Xs, Width = size - 12 }; body.Children.Add(label);
        try
        {
            var document = NewDocument(); ReadLibraryDocument(path, document);
            body.Children.Insert(0, new XyvThumbnail(document.Visual as XyvNativeScene)
            { Width = size - 12, Height = size * .68, HorizontalAlignment = HorizontalAlignment.Center });
            if (document.Animations.Count > 0)
            {
                var caption = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs, HorizontalAlignment = HorizontalAlignment.Center };
                caption.Children.Add(EditorIconGlyphs.Create(EditorIconPaths.Play, 10, EditorTheme.TextSub));
                body.Children.Remove(label); caption.Children.Add(label); body.Children.Add(caption);
            }
        }
        catch (Exception error) { label.Text += "（不可预览）"; ToolTip.SetTip(label, error.Message); }
        var button = new Button { Content = body, Width = size, Height = size * .68 + 42 };
        EditorCollectionStyles.ConfigureAssetCard(button);
        if (size > 100 && _sharedLibrary.Contains(path))
            body.Children.Add(new TextBlock { Text = VectorAssetLibrary.FolderLabel(_sharedLibrary.FolderOf(path)),
                FontSize = 10, Foreground = EditorTheme.TextSub, TextAlignment = TextAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis });
        button.Click += (_, _) => Run(open); ToolTip.SetTip(button, path);
        if (_sharedLibrary.Contains(path)) { AttachAssetMenu(button, path); WireAssetDrag(button, path); }
        if (_graphicsTree?.SelectedNode?.Path == path) EditorCollectionStyles.PaintAssetCard(button, true);
        return button;
    }
}