using Avalonia.Controls;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    internal bool IsLocatingToolResource { get; private set; }
    internal Action<string>? XylBrowserLocation { get; set; }
    internal event Action? ProjectPageRequested;

    internal void LocateInManager(string path)
    {
        _wb.SwitchTo(PageId.Project);
        ProjectPageRequested?.Invoke();
        if (_resourceSearch.Length > 0) { SetResourceSearch(""); ClearSearchRequested?.Invoke(); }
        SetScope(ProjectResourceScope.All);
        LocateToolResource(path);
    }

    internal void LocateToolResource(string path)
    {
        path = Path.GetFullPath(path);
        XylBrowserLocation?.Invoke(path);
        IsLocatingToolResource = true;
        try
        {
            if (!_nodes.ContainsKey(path) && _resourceSearch.Length > 0)
            { SetResourceSearch(""); ClearSearchRequested?.Invoke(); }
            if (!_nodes.ContainsKey(path)) RevealAllRequested?.Invoke();
            if (!_nodes.TryGetValue(path, out var item) || item.Tag is not ProjectFileNode node)
            { ReportLocationFailure(path); return; }
            _building = true;
            try { ExpandResourceParents(path); }
            finally { _building = false; }
            _projectTree.UpdateLayout();
            SelectResource(node, false);
            _projectTree.UpdateLayout();
            // Selection belongs to the TreeView model, not the realization state of a row.
            if (SelectedNode is not { } selected || !_nodes.Comparer.Equals(selected.Path, path))
            { ReportLocationFailure(path); return; }
            if (_nodes.TryGetValue(path, out var selectedItem)) selectedItem.BringIntoView();
            if (_status.Text?.StartsWith("未能定位资源：", StringComparison.Ordinal) == true) _status.Text = "";
            _wb.Log.Write($"[XYA/定位] 已定位资源：{path}");
        }
        finally { IsLocatingToolResource = false; }
    }

    private void ExpandResourceParents(string path)
    {
        var ancestors = new Stack<TreeViewItem>();
        for (string? parent = Path.GetDirectoryName(path); parent is not null && _nodes.TryGetValue(parent, out var item);
            parent = Path.GetDirectoryName(parent)) ancestors.Push(item);
        foreach (var item in ancestors) item.IsExpanded = true;
    }

    private void ReportLocationFailure(string path)
    {
        _status.Text = $"未能定位资源：{path}";
        _wb.Log.Write($"[XYA/定位] {_status.Text}");
    }
}
