using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private string _sourceSnapshot = "";
    private void UpdateSourcePosition()
    {
        string text = _source.Text ?? ""; int line = 1, column = 1;
        for (int i = 0; i < Math.Clamp(_source.CaretOffset, 0, text.Length); i++)
            if (text[i] == '\n') { line++; column = 1; } else column++;
        _sourcePosition.Text = $"行 {line} · 列 {column} · JSON";
    }
    private void SyncSource()
    {
        _timer.Stop(); _syncing = true;
        try { _sourceSnapshot = _document.Source; _source.Text = _sourceSnapshot; _draft = false; IndexSource(); }
        finally { _syncing = false; }
        _sourceFeedback.Foreground = EditorTheme.TextSub; _sourceFeedback.Text = "JSON 已同步";
    }
    private bool FlushSource()
    {
        _timer.Stop(); if (!_draft) return true;
        try
        {
            bool changed = _document.ApplySource(_source.Text ?? "");
            _sourceSnapshot = _source.Text ?? ""; _draft = false; IndexSource();
            _sourceFeedback.Foreground = EditorTheme.TextSub; _sourceFeedback.Text = "JSON 已同步";
            if (changed) FinishSourceChange(false); else Status("JSON 已同步");
            SelectFromSource(); return true;
        }
        catch (Exception e) { _sourceFeedback.Foreground = Brushes.IndianRed; _sourceFeedback.Text = $"JSON 无效：{e.Message} · 保留上次有效数据"; Status(_sourceFeedback.Text!); return false; }
    }
    private void FinishSourceChange(bool sync)
    {
        Refresh(sync); AutoSave();
    }
    private void History(bool redo) => Run(() =>
    {
        if (_draft) { if (!redo) { SyncSource(); Refresh(false); } return; }
        if (redo ? _document.Redo() : _document.Undo()) FinishSourceChange(true);
    });
    private void HandleKeys(object? sender, KeyEventArgs e)
    {
        if (IsSaveShortcut(e)) { e.Handled = true; _ = SaveAsync(false); return; }
        if (_source.IsKeyboardFocusWithin && e.KeyModifiers == KeyModifiers.Control && e.Key == Key.Enter)
        { e.Handled = true; FlushSource(); return; }
        if (_source.IsKeyboardFocusWithin || ShortcutBlocked(e)) return;
        if (MatchesShortcut("edit.undo", e)) { e.Handled = true; History(false); }
        else if (IsRedoShortcut(e)) { e.Handled = true; History(true); }
        else if (MatchesShortcut("edit.search", e)) { e.Handled = true; _search.Focus(); }
    }

    internal Task SaveCurrentAssetAsync() => SaveAsync(false);

    private void SaveBoundPackage(XuanYu.Editor.Xya.ProjectResources resources, Guid id)
    {
        _path = resources.UpdateEntityPackage(id, _document);
        RefreshPackageCaption(); Status("已保存项目资源：" + _path);
    }

    internal void SaveBoundAsset(List<string> issues)
    {
        if (!FlushSource()) { issues.Add("XYS：JSON 草稿无效。"); return; }
        if (HasIndependentAsset)
        {
            if (HasIndependentPendingEdits) SaveIndependent(false);
            if (HasIndependentPendingEdits) issues.Add("XYS：独立资产仍有未保存修改。");
        }
        else if (_packageId is Guid id) SaveBoundPackage(RequireProjectStorage(), id);
        else if (_document.CanUndo) issues.Add("XYS：未命名资源包，请在 XYS 中首次保存。");
    }
}