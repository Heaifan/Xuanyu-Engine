using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class ProjectWorkspaceCenter
{
    private Button ViewButton(bool tiles, string label, string geometry)
    {
        var button = new Button { Content = new Avalonia.Controls.Shapes.Path { Data = EditorSvgGeometry.Parse(geometry),
            Width = 14, Height = 14, Stretch = Stretch.Uniform, Stroke = _tiles == tiles ? EditorTheme.Accent : EditorTheme.TextMain,
            StrokeThickness = 1.2 } };
        EditorControlStyles.ApplyButton(button); button.Width = 28; button.Padding = new Thickness(0);
        EditorToolStyles.Paint(button, _tiles == tiles); ToolTip.SetTip(button, label);
        Avalonia.Automation.AutomationProperties.SetName(button, label);
        button.Click += (_, _) => { _tiles = tiles; Refresh(); }; return button;
    }

    private Button Entry(ProjectFileNode node, bool searching)
    {
        var label = new TextBlock { Text = node.Name, TextTrimming = TextTrimming.CharacterEllipsis,
            FontSize = EditorControlStyles.FontSize, VerticalAlignment = VerticalAlignment.Center };
        var metadata = Detail(searching ? Path.GetRelativePath(_commands.Snapshot!.Path, node.Path) :
            node.IsDirectory ? $"{node.Children.Count} 项" : SizeText(node.Bytes));
        Control visual = node.Kind == ProjectResourceKind.XysAsset ? LeftSvgIcon.CreateFile(node, _tiles ? 48 : 16) : _tiles ? Thumbnail(node, 96, 64) : node.IsDirectory ? LeftSvgIcon.CreateBoundFolder(_wb.Project.Resources!.ResolveFolderBinding(node.Path)) : LeftSvgIcon.CreateFile(node);
        Control content;
        if (_tiles)
        {
            label.MaxWidth = 128; label.TextAlignment = TextAlignment.Center; metadata.MaxWidth = 128;
            metadata.TextWrapping = TextWrapping.NoWrap; metadata.TextTrimming = TextTrimming.CharacterEllipsis;
            content = new StackPanel { Spacing = 3, HorizontalAlignment = HorizontalAlignment.Center, Children = { visual, label, metadata } };
        }
        else
        {
            var row = new Grid { ColumnDefinitions = new(searching ? "24,*,2*" : "24,*,88") };
            row.Children.Add(visual); Grid.SetColumn(label, 1); row.Children.Add(label);
            Grid.SetColumn(metadata, 2); row.Children.Add(metadata); content = row;
        }
        var button = new Button { Content = content }; EditorControlStyles.ApplyButton(button);
        if (_tiles) { button.Width = 140; button.Height = 108; button.Margin = new Thickness(0, 0, 6, 6); }
        else { button.HorizontalAlignment = button.HorizontalContentAlignment = HorizontalAlignment.Stretch; }
        ToolTip.SetTip(button, Path.GetRelativePath(_commands.Snapshot!.Path, node.Path));
        button.ContextMenu = _commands.BuildResourceMenu(node);
        button.Click += (_, _) =>
        {
            if (node.IsDirectory) _commands.SelectResource(node);
            else _commands.LocateToolResource(node.Path);
        };
        return button;
    }
}