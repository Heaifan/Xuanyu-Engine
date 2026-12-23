using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    internal void OpenToolResource(string path)
    {
        if (_nodes.TryGetValue(Path.GetFullPath(path), out var item) && item.Tag is ProjectFileNode node && CanOpenToolResource(node))
            OpenCurrentToolNode(node.Path);
        else _wb.Log.Write($"[XYA/打开] 专业资源已改变，请刷新后重试：{path}");
    }
}