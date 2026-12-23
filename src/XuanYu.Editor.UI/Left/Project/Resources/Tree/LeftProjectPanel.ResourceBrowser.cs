using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    internal string ProjectCount => $"{Math.Max(0, _nodes.Count - 1 - _fileCount)} 个目录 · {_fileCount} 个文件";
    internal string SceneCount => $"场景 · {_fileCount} 个场景 · {_entityNodes.Count} 个实体";
    internal int GraphicCount { get; private set; }
    private int _fileCount;
    private HashSet<string>? _beforeSearch;
    private bool _searching;

    private HashSet<string> SavedExpansion(ProjectFileNode snapshot, bool scopeChanged)
    {
        if (!_searching) RememberEntityExpansion();
        bool searching = !string.IsNullOrWhiteSpace(_resourceSearch);
        var expanded = _nodes.Where(p => p.Value.IsExpanded).Select(p => p.Key).ToHashSet(_nodes.Comparer);
        if (scopeChanged || Snapshot?.Path != snapshot.Path) _beforeSearch = null;
        else if (!_searching && searching) _beforeSearch = expanded;
        else if (!searching && _beforeSearch is not null) { expanded = _beforeSearch; _beforeSearch = null; }
        _searching = searching;
        return expanded;
    }

    private void CountVisibleResources()
    {
        _fileCount = GraphicCount = 0;
        foreach (var item in _nodes.Values)
        {
            if (item.Tag is not ProjectFileNode { IsDirectory: false } file) continue;
            _fileCount++;
            if (file.Kind == ProjectResourceKind.Vector) GraphicCount++;
        }
    }

    internal void OpenLibraryFile(string path)
    {
        if (!_nodes.TryGetValue(path, out var row) || row.Tag is not ProjectFileNode node)
        { ReportLocationFailure(path); return; }
        if (CanOpenToolResource(node)) ToolResourceOpenRequested?.Invoke(node.Path);
        else if (!_wb.IsSimulating)
        {
            ProjectPageRequested?.Invoke();
            LocateToolResource(path);
        }
    }
}
