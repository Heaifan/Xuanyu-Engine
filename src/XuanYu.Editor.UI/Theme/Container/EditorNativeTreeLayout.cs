using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal static class EditorNativeTreeLayout
{
    internal static void Apply(TreeViewItem item, int depth, bool[] continuations, bool isLast)
    {
        bool leaf = item.Items.Count == 0;
        item.MinHeight = EditorContainerStyles.TreeRowHeight;
        item.Padding = new Thickness(0);
        item.BorderThickness = new Thickness(2, 0, 0, 0);
        item.Resources["TreeViewItemBorderBrush"] = Brushes.Transparent;
        item.Resources["TreeViewItemBorderBrushPointerOver"] = Brushes.Transparent;
        item.Resources["TreeViewItemBorderBrushSelected"] = EditorTheme.Accent;
        item.Resources["TreeViewItemBorderBrushSelectedPointerOver"] = EditorTheme.Accent;
        item.Resources["TreeViewItemBorderBrushSelectedPressed"] = EditorTheme.Accent;
        item.TemplateApplied += (_, e) =>
        {
            // 保留 Fluent 的原生展开按钮、选中态和键盘行为，仅替换标题的布局列。
            if (e.NameScope.Find<Grid>("PART_Header") is not { } header ||
                e.NameScope.Find<Panel>("PART_ExpandCollapseChevronContainer") is not { } chevron ||
                e.NameScope.Find<ContentPresenter>("PART_HeaderPresenter") is not { } presenter) return;
            header.Margin = new Thickness(0);
            header.Height = EditorContainerStyles.TreeRowHeight;
            header.ColumnDefinitions = new ColumnDefinitions(leaf ? "Auto,5,*" : "Auto,17,*");
            chevron.Margin = new Thickness(0);
            chevron.HorizontalAlignment = HorizontalAlignment.Center;
            chevron.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(chevron, 1);
            Grid.SetColumn(presenter, 2);
            presenter.VerticalAlignment = VerticalAlignment.Center;
            presenter.HorizontalAlignment = HorizontalAlignment.Stretch;
            header.Children.Add(new LeftTreeGuide(depth, continuations, isLast, leaf));
        };
    }

    internal static Control Caption(string label, bool root, XuanYu.Editor.Xya.FolderSystem? system = null)
    {
        var icon = LeftSvgIcon.CreateBoundFolder(system);
        var title = new TextBlock { Text = label, FontSize = EditorControlStyles.FontSize,
            FontWeight = root ? FontWeight.SemiBold : FontWeight.Normal,
            TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
        var grid = new Grid { ColumnDefinitions = new("21,*"), Children = { icon } };
        Grid.SetColumn(title, 1); grid.Children.Add(title);
        if (system is { } value)
        {
            grid.ColumnDefinitions = new("21,*,Auto");
            var tag = new TextBlock { Text = value.ToString().ToUpperInvariant(), Foreground = ToolBrandIcon.FolderColor(system),
                FontSize = 10, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 4, 0) };
            Grid.SetColumn(tag, 2); grid.Children.Add(tag);
        }
        return grid;
    }
}