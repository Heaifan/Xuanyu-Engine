using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xys;
namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private LeftProjectPanel? _browserCommands;

    private void ConnectBrowserCommands(LeftProjectPanel commands, Action<string> open)
    {
        _browserCommands = commands; commands.ResourceFilesChanged += BrowserFilesChanged;
        commands.XysFileOperationGuard = RequireSavedBrowserDocument;
        Bind(_projectTree!, false); Bind(_assetTree!, true);
        void Bind(ResourceBrowserTree tree, bool library)
        {
            tree.ResourceMenuFactory = node => BrowserMenu(node, library, open);
            tree.BindResourceRow = commands.BindBrowserRow;
            commands.BindBrowserDragSurface(tree);
            tree.KeyDown += async (_, e) =>
            {
                if (!ShortcutBlocked(e) && library && MatchesShortcut("edit.rename", e) && tree.SelectedTarget is { } target)
                { e.Handled = true; RenameBrowserDefinition(target); return; }
                await commands.HandleBrowserResourceKey(tree.SelectedTarget, e);
            };
        }
    }

    private void DisconnectBrowserCommands()
    {
        if (_browserCommands is not { } commands) return;
        commands.ResourceFilesChanged -= BrowserFilesChanged;
        commands.XysFileOperationGuard = null; _browserCommands = null;
    }
    private void RequireSavedBrowserDocument()
    {
        if (!HasIndependentPendingEdits) return;
        try { RequireValidSource(); SaveIndependent(false); }
        catch (Exception e)
        {
            Status("自动保存失败，已取消文件操作：" + e.Message);
            throw new InvalidOperationException("自动保存失败，已取消文件操作。", e);
        }
        if (HasIndependentPendingEdits) throw new InvalidOperationException("保存后仍有未提交编辑，已取消文件操作。");
    }

    private ContextMenu BrowserMenu(ProjectFileNode node, bool library, Action<string> open)
    {
        var menu = _browserCommands!.BuildResourceMenu(node, open, library);
        if (node.IsDirectory) return menu;
        menu.Items.Insert(0, Menu("在另一视图中定位", () => LocateInBrowser(node.Path, !library)));
        if (library) menu.Items.Insert(1, Menu(ShortcutHint("重命名资产定义", "edit.rename"), () => RenameBrowserDefinition(node)));
        return menu;
    }

    private void RenameBrowserDefinition(ProjectFileNode target) =>
        OpenIndependentAsset(target.Path, _browserCommands!, () => ResourceName(_section, _resource));

    private void OpenBrowserCreationMenu(Control anchor)
    {
        if (_browserCommands is null || _browserCatalog is null) { NewResource(); return; }
        var selected = (_libraryPage ? _assetTree : _projectTree)?.SelectedTarget;
        var target = selected is { IsDirectory: true } ? selected :
            _browserCatalog.Root.Descendants().FirstOrDefault(n => n.IsDirectory && selected is not null &&
                n.Path == Path.GetDirectoryName(selected.Path)) ?? _browserCatalog.Root;
        _browserCommands.OpenBrowserCreationMenu(anchor, target);
    }

    private void BindBrowserBlankMenu(Control surface)
    {
        surface.ContextRequested += (sender, e) =>
        {
            if (_libraryPage || _browserCommands is null || _browserCatalog is null || e.Handled ||
                e.Source is not Control source || !e.TryGetPosition(surface, out _)) return;
            if (source is ResourceBrowserTreeRow || source.GetVisualAncestors().OfType<ResourceBrowserTreeRow>().Any()) return;
            _browserCommands.OpenBrowserBlankMenu(surface, e, _browserCatalog.Root);
        };
    }

    private void BrowserFilesChanged() => Run(() =>
    {
        if (_browserStorage is not { } storage) return;
        _browserCatalog = new(storage);
        if (!HasIndependentAsset) { Refresh(false); return; }
        var asset = storage.ResolveAsset(_independentId);
        if (asset is null)
        {
            if (HasIndependentPendingEdits) { Status("当前资产已移除，未保存文档仍保留。"); return; }
            RestoreLegacyDocument(); Refresh(true); return;
        }
        _path = asset.SourcePath;
        if (HasIndependentPendingEdits) { Refresh(false); return; }
        _document = new XysEditDocument(BuildIndependentWorkspace(storage, _independentId, _independent!));
        Refresh(true);
    });
}