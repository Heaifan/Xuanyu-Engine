using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private Grid _columnHeader = null!, _workflowContent = null!;
    private ScrollViewer _workflowScroll = null!;
    private readonly List<(ColumnDefinition Column, int Depth)> _instructionColumns = [];
    private double _instructionWidth = 162;
    private int _visibleDepth;

    private Control BuildWorkflowBody()
    {
        var body = new Grid { RowDefinitions = new("Auto,*,Auto,Auto") };
        var heading = new Grid { ColumnDefinitions = new("*,Auto"), Margin = new Thickness(EditorSpacing.Lg, EditorSpacing.Sm) };
        var name = _assetHeading; name.FontWeight = FontWeight.SemiBold;
        heading.Children.Add(name); _workflowCount.Foreground = EditorTheme.TextSub; Place(heading, _workflowCount, 1);
        body.Children.Add(new Border { Child = heading, Background = EditorTheme.TabIdle,
            BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0, 0, 0, 1) });
        var header = _columnHeader = WorkflowColumns(); header.Margin = new Thickness(EditorSpacing.Xl, EditorSpacing.Xs, EditorSpacing.Xl, EditorSpacing.Micro);
        header.Height = 22; header.Focusable = false;
        var marker = ColumnCaption("断"); ToolTip.SetTip(marker, "断点 · 单击切换 / F9");
        Place(header, marker, 0); Place(header, ColumnCaption("序号"), 2); Place(header, ColumnCaption("指令"), 4);
        Place(header, ColumnCaption("参数 / 表达式"), 5); Place(header, ColumnCaption("注释（可选）"), 6);
        _rows.Spacing = EditorSpacing.Xs;
        var content = _workflowContent = new Grid { RowDefinitions = new("Auto,Auto,*"), Background = Brushes.Transparent };
        content.Children.Add(header); Grid.SetRow(_rows, 1); content.Children.Add(_rows);
        Grid.SetRow(_blankDrop, 2); content.Children.Add(_blankDrop);
        var scroll = _workflowScroll = new ScrollViewer { Content = content, Background = Brushes.Transparent, Focusable = false,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
        scroll.ScrollChanged += (_, _) => UpdateWorkflowWidth();
        _blankDrop.MinHeight = 32;
        WireBlankDrop(_blankDrop); WireBlankDrop(scroll);
        Grid.SetRow(scroll, 1); body.Children.Add(scroll);
        var hint = Hint("单击圆点 / F9 切换断点 · 拖动调整顺序 · Enter / 离开提交 · Esc 取消 · 双击注释编辑"); hint.Margin = new Thickness(EditorSpacing.Lg, EditorSpacing.Sm);
        Grid.SetRow(hint, 2); body.Children.Add(hint);
        var tabs = BuildDocumentTabs(); Grid.SetRow(tabs, 3); body.Children.Add(tabs); return body;
    }
    private static TextBlock ColumnCaption(string label) => new()
    { Text = label, FontSize = 11, Foreground = EditorTheme.TextSub, TextWrapping = TextWrapping.NoWrap,
        TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
    private int VisibleDepth(IReadOnlyList<XyrWorkflowStep> steps) => steps.Where(s => s.Then is not null && !_collapsed.Contains(s.Id))
        .Select(s => 1 + Math.Max(VisibleDepth(s.Then!), VisibleDepth(s.Else ?? []))).DefaultIfEmpty(0).Max();

    private Grid WorkflowColumns(int depth = 0)
    {
        var grid = new Grid { ColumnDefinitions = new("20,12,28,16,108,5*,1.4*,20,20"), ColumnSpacing = EditorSpacing.Sm };
        var column = grid.ColumnDefinitions[4]; column.Width = new GridLength(_instructionWidth - depth * 16);
        _instructionColumns.Add((column, depth)); return grid;
    }

    private void UpdateWorkflowWidth()
    {
        double viewport = _workflowScroll.Viewport.Width;
        double width = Math.Max(viewport > 0 ? viewport : 700, 700 + _visibleDepth * 16);
        _workflowContent.Width = width;
        // Branch containers consume 16 DIP on the left. Subtract that from the instruction column only.
        _instructionWidth = Math.Max(72 + _visibleDepth * 16, Math.Min(152, Math.Round(width * .18)) - 26);
        foreach (var (column, depth) in _instructionColumns)
            column.Width = new GridLength(_instructionWidth - depth * 16);
    }
}