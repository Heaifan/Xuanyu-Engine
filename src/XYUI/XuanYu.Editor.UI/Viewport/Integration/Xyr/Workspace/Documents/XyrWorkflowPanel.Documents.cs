using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using XuanYu.Editor.Xyr;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private readonly StackPanel _documentTabs = new() { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs };
    private string _tabSignature = "";
    private Control BuildDocumentTabs()
    {
        var bar = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = EditorSpacing.Xs, Margin = new Thickness(EditorSpacing.Xs, EditorSpacing.Micro) };
        bar.Children.Add(new ScrollViewer { Content = _documentTabs,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled });
        var add = new Button(); EditorToolStyles.Configure(add, "新建机制", EditorIconPaths.Add, "");
        add.Click += (_, _) => Run(NewAsset); Place(bar, add, 1);
        return new Border { Child = bar, Background = EditorTheme.PanelHeaderBg,
            BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0, 1, 0, 0) };
    }
    private string DocumentName(XyrWorkflowDocument document) => document.Path is { } path
        ? Path.GetFileNameWithoutExtension(path) : "草稿 " + (_documents.IndexOf(document) + 1);
    private void RefreshDocumentTabs()
    {
        string signature = string.Join("|", _documents.Select(d => DocumentName(d) + ":" + d.IsDirty + ":" + ReferenceEquals(d, _active)));
        if (signature == _tabSignature) return;
        _tabSignature = signature; _documentTabs.Children.Clear();
        foreach (var document in _documents)
        {
            var tab = new Button { Content = DocumentName(document) + (document.IsDirty ? " *" : "") };
            TopToolRow.StyleButton(tab); tab.Focusable = false; tab.Click += (_, _) => Run(() => SwitchDocument(document));
            var close = new Button { Content = WorkflowGlyph(EditorIconPaths.Close) };
            EditorToolStyles.ApplyButton(close); close.Width = 24; close.MinWidth = 0; close.Padding = new Thickness(0);
            ToolTip.SetTip(close, ShortcutHint("关闭机制页签（不删除资产）", "workspace.closeDocument")); close.Click += (_, _) => Run(() => CloseDocument(document));
            var group = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 0 };
            group.Children.Add(EditorNavigationLayout.DocumentTab(tab, ReferenceEquals(document, _active)));
            group.Children.Add(close); _documentTabs.Children.Add(group);
        }
    }
    private void PrepareDocumentSwitch()
    {
        FlushInline(); _rows.Focus(); _sourceTimer.Stop(); ApplySource();
        _flushInline = null; _inlineDirty = null;
    }
    private void SwitchDocument(XyrWorkflowDocument document)
    {
        if (ReferenceEquals(document, _active)) return;
        PrepareDocumentSwitch(); ActivateDocument(document);
    }
    private void ActivateDocument(XyrWorkflowDocument document)
    {
        ClearDiagnostics();
        _active = document; _active.Draft.Registry = _registry;
        _selected = null; _insertion = null; _collapsed.Clear();
        if (document.AssetId is Guid id && document.Path is { } oldPath && !File.Exists(oldPath))
            document.Path = _resources.InspectReferences().Find(id) ?? oldPath;
        _sourceSteps = null; RestoreDocumentSource(); RefreshEditor();
        if (document.PendingSource is not null) ShowRight(1);
        if (document.Path is { } path && File.Exists(path)) _assets.LocateToolResource(path);
    }
    internal void HandleCloseDocumentKey(object? sender, KeyEventArgs e)
    {
        if (ShortcutBlocked(e) || !MatchesShortcut("workspace.closeDocument", e)) return;
        e.Handled = true; Run(() => CloseDocument(_active));
    }
    private void CloseDocument(XyrWorkflowDocument document)
    {
        if (ReferenceEquals(document, _active)) PrepareDocumentSwitch();
        if (!document.IsDirty) { RemoveDocument(document); return; }
        _assets.ShowPrompt("关闭机制", "「" + DocumentName(document) + "」有未保存修改。取消可返回保存。",
            null, "放弃并关闭", () => RemoveDocument(document), this, dangerous: true);
    }
    private void RemoveDocument(XyrWorkflowDocument document)
    {
        int index = _documents.IndexOf(document); _documents.RemoveAt(index); _tabSignature = "";
        if (!ReferenceEquals(document, _active)) { RefreshDocumentTabs(); return; }
        if (_documents.Count == 0) _documents.Add(new XyrWorkflowDocument());
        ActivateDocument(_documents[Math.Min(index, _documents.Count - 1)]);
    }
}