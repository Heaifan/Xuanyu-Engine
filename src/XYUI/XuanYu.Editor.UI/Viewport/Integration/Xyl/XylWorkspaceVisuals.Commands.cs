using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal static partial class XylWorkspaceVisuals
{
    internal static Button Command(string name, string icon, Action action, bool labeled = false, string? shortLabel = null, bool local = false)
    {
        var button = new Button();
        EditorToolStyles.Configure(button, name, icon, shortLabel, toolbar: !local, iconOnly: !labeled);
        if (!labeled) { button.Padding = new Thickness(0); if (local) button.Width = 28; }
        button.VerticalAlignment = VerticalAlignment.Center;
        button.Click += (_, _) => action();
        return button;
    }

    internal static Button ModeButton(string name, Action action)
    {
        var button = new Button();
        string? path = name switch { "表格" => EditorIconPaths.TableView, "节点" => EditorIconPaths.NodeView, "GUI" => EditorIconPaths.GuiView, "双栏" => EditorIconPaths.SplitView, "源码" => EditorIconPaths.SourceView, "检查器" => EditorIconPaths.InspectorView, "预览" => EditorIconPaths.PreviewView, "网格" => EditorIconPaths.Grid, "吸附" => EditorIconPaths.Snap, "导航" => EditorIconPaths.NavigatorView, "实验准备" => EditorIconPaths.TableView,
            "分屏" => EditorIconPaths.SplitView, "结果分析" => EditorIconPaths.ExperimentWorkspace, _ => null };
        if (path is not null) EditorToolStyles.Configure(button, name, path, toolbar: true);
        else { button.Content = name; TopToolRow.StyleButton(button); }
        button.Height = button.MinHeight = 36;
        button.VerticalAlignment = VerticalAlignment.Center;
        button.VerticalContentAlignment = VerticalAlignment.Center;
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.Click += (_, _) => action(); return button;
    }

}
