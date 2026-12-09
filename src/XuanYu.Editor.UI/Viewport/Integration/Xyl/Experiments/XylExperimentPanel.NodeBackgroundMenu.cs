using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private void OpenNodeBackgroundMenu()
    {
        var menu = new ContextMenu();
        void Add(string label, Action command)
        {
            var item = new MenuItem { Header = label };
            item.Click += (_, _) => Run(command); menu.Items.Add(item);
        }
        Add("添加对象…", () => Pick(false));
        Add("添加模型…", () => Pick(true));
        Add("全选节点 · Ctrl+A", SelectAllNodes);
        Add("粘贴节点 · Ctrl+V", PasteNodes);
        Add("自动布局", () => { _nodePositions.Clear(); RefreshNodes(); _nodeCanvas.ResetViewAtOrigin(); });
        Add("适应画布 · Home", _nodeCanvas.FitAll);
        _nodeCanvas.ContextMenu = menu;
        menu.Closed += (_, _) => { if (_nodeCanvas.ContextMenu == menu) _nodeCanvas.ContextMenu = null; };
        menu.Open(_nodeCanvas);
    }
}