using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private bool _graphicsBrowserEnabled;
    private bool? _graphicsMotion;
    internal string GraphicSearch => _resourceSearch;
    internal bool GraphicPathVisible(string path) => _visiblePaths.Contains(path);
    internal string DropDirectory => TargetDirectory(null);

    internal void ConfigureGraphicsTree(bool enabled, bool? motion)
    {
        if (_graphicsBrowserEnabled == enabled && _graphicsMotion == motion) return;
        _graphicsBrowserEnabled = enabled; _graphicsMotion = motion;
        if (Snapshot is not { } snapshot) return;
        _building = true;
        try { RenderSnapshot(snapshot); }
        finally { _building = false; }
        ResourceSelectionChanged?.Invoke();
    }
    private void ApplyGraphicsFilter()
    {
        if (!_graphicsBrowserEnabled || _graphicsMotion is null || Context.Resources is not { } resources) return;
        var library = resources.Graphics;
        var candidates = library.Search("").Where(_visiblePaths.Contains).ToArray();
        var matches = library.FilterByMotion(candidates, _graphicsMotion).ToHashSet(_nodes.Comparer);
        foreach (string path in candidates)
            if (!matches.Contains(path)) _visiblePaths.Remove(path);
    }
    private Control GraphicFileCaption(ProjectFileNode node)
    {
        var row = (Grid)FileCaption(node.Name);
        if (node.Kind == ProjectResourceKind.XysAsset)
        {
            row.Children.RemoveAt(0);
            row.Children.Insert(0, LeftSvgIcon.CreateFile(node));
        }
        if (!_graphicsBrowserEnabled || node.Kind != ProjectResourceKind.Vector || Context.Resources is not { } resources ||
            !resources.Graphics.Contains(node.Path)) return row;
        try
        {
            var document = XyvDocument.CreateBlank(XyvNativeScene.Compile);
            resources.Graphics.OpenAsset(node.Path, document);
            row.Children.RemoveAt(0);
            row.Children.Insert(0, new XyvThumbnail(document.Visual as XyvNativeScene)
            { Width = 20, Height = 18, VerticalAlignment = VerticalAlignment.Center });
        }
        catch (Exception error) { ToolTip.SetTip(row, error.Message); }
        return row;
    }
    internal void SelectGraphicThumbnail(string path)
    {
        if (!_nodes.TryGetValue(path, out var item) || item.Tag is not ProjectFileNode node) return;
        IsLocatingToolResource = true;
        try { SelectResource(node, false); }
        finally { IsLocatingToolResource = false; }
    }
}