using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private readonly List<string> _resourceClipboard = [];
    private bool _cutResources;

    private void ClearResourceClipboard() { _resourceClipboard.Clear(); _cutResources = false; }

    private Task CopyResourcesAsync(ProjectFileNode? target, bool cut)
    {
        if (cut) RequireFileManager();
        var nodes = OperationNodes(target);
        _resourceClipboard.Clear(); _resourceClipboard.AddRange(nodes.Select(n => n.Path));
        _cutResources = cut;
        _status.Text = $"已{(cut ? "剪切" : "复制")} {nodes.Length} 项，选择目标目录后粘贴。";
        if (!cut) _status.Text += "副本获得新 GUID，内容中的引用保持原样。";
        return Task.CompletedTask;
    }

    private Task PasteResourcesAsync(ProjectFileNode? target)
    {
        var resources = RequireResources(); string parent = TargetDirectory(target);
        if (_resourceClipboard.Count == 0) throw new InvalidOperationException("没有待粘贴的资源。");
        ApplyFileOperation(resources, () => TransferResources(resources, parent, _resourceClipboard.ToArray(), _cutResources));
        return Task.CompletedTask;
    }

    private async Task MoveResourcesAsync(ProjectFileNode? target)
    {
        RequireFileManager(); var resources = RequireResources(); var nodes = OperationNodes(target);
        string? parent = await PickFolderAsync("选择当前项目内的目标目录");
        if (parent is null) return;
        ApplyFileOperation(resources, () => TransferResources(resources, parent, nodes.Select(n => n.Path).ToArray(), true, false));
    }

    private string? TransferResources(ProjectResources resources, string parent, string[] paths, bool move, bool consume = true)
    {
        if (move) RequireFileManager();
        string? last = null;
        foreach (string path in paths)
        {
            bool sameFolder = Path.GetRelativePath(parent, Path.GetDirectoryName(path)!) == ".";
            if (move && sameFolder) { if (consume) _resourceClipboard.Remove(path); continue; }
            string? name = !move && sameFolder ? CopyName(path, parent) : null;
            last = move ? resources.Move(path, parent, name) : resources.Copy(path, parent, name);
            _wb.Log.Write($"[XYA/{(move ? "移动" : "复制")}] {path} → {last}");
            if (move && consume) _resourceClipboard.Remove(path);
        }
        return last;
    }

    private static string CopyName(string source, string parent)
    {
        bool directory = Directory.Exists(source);
        string stem = directory ? Path.GetFileName(source) : Path.GetFileNameWithoutExtension(source);
        string ext = directory ? "" : Path.GetExtension(source);
        for (int i = 1; ; i++)
        {
            string name = $"{stem}-副本{(i == 1 ? "" : i.ToString())}{ext}";
            string target = Path.Combine(parent, name);
            if (!Path.Exists(target) && !Path.Exists(target + ".asset-id")) return name;
        }
    }
}