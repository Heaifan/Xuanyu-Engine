using Avalonia.Controls;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    internal bool IsLocatingToolResource { get; private set; }

    internal void LocateInManager(string path)
    {
        _wb.SwitchTo(PageId.Project);
        if (_resourceSearch.Length > 0) { SetResourceSearch(""); ClearSearchRequested?.Invoke(); }
        SetScope(ProjectResourceScope.All);
        LocateToolResource(path);
    }

    internal void LocateToolResource(string path)
    {
        path = Path.GetFullPath(path);
        IsLocatingToolResource = true;
        try
        {
            if (!_nodes.ContainsKey(path) && _resourceSearch.Length > 0)
            {
                SetResourceSearch(""); ClearSearchRequested?.Invoke();
            }
            if (!_nodes.TryGetValue(path, out var item) || item.Tag is not ProjectFileNode node)
            { ReportLocationFailure(path); return; }
            _building = true;
            try { ExpandResourceParents(path); }
            finally { _building = false; }
            // Realize the expanded branch before selecting its nested row.
            _projectTree.UpdateLayout();
            SelectResource(node, false);
            if (!ReferenceEquals(_projectTree.SelectedItem, item) || !item.IsSelected)
            { ReportLocationFailure(path); return; }
            item.BringIntoView();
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