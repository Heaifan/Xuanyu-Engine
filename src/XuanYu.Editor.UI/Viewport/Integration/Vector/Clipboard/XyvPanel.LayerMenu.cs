namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private void RunLayerMenu(string action)
    {
        switch(action)
        {
            case "rename": _layers.FocusSelection(); RenameSelected(); break;
            case "copy": CopyLayers(false); break;
            case "cut": CopyLayers(true); break;
            case "paste": PasteLayers(false); break;
            case "top": MoveSelected(int.MaxValue); break;
            case "bottom": MoveSelected(int.MinValue); break;
            case "up": MoveSelected(1); break;
            case "down": MoveSelected(-1); break;
        }
    }
}