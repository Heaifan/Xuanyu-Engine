using Avalonia;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private void ApplyAutoLayout()
    {
        RequireSource();
        var arranged = XylMathAutoLayout.Arrange(_graph, node =>
        {
            var size = GraphCardSize(node, _wirePorts[node].Count);
            return (size.Width, size.Height);
        });
        _positions.Clear();
        foreach (var (node, position) in arranged) _positions[KeyOf(node)] = new Point(position.X, position.Y);
        RefreshGraph();
        _graphCanvas.FitAll();
        _status("数学节点已按输入 / 处理 / 输出排版");
    }
}