using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.VisualTree;
using Avalonia.Media;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;
internal sealed partial class XyrWorkflowPanel
{
    private void RefreshEditor()
    {
        if (_selected is Guid id && !_draft.Has(id)) _selected = null;
        RefreshRows(); RefreshInspector(); RefreshAssetHeading();
    }
    private void RefreshRows()
    {
        _rows.Children.Clear(); _rowViews.Clear(); _selectedBorder = null; _selectedLine = 0; int line = 0;
        _visibleDepth = VisibleDepth(_draft.Steps);
        _instructionColumns.Clear(); _instructionColumns.Add((_columnHeader.ColumnDefinitions[4], 0));
        UpdateWorkflowWidth();
        RenderBlock(_rows, _draft.Steps, XyrWorkflowSlot.Root(0), ref line, 0);
        _workflowCount.Text = $"{line} 条指令";
        _blankDrop.Child = line == 0 ? new TextBlock { Text = "将右侧积木拖入工作流任意空白处，或双击添加",
            Foreground = EditorTheme.TextSub, HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(EditorSpacing.Lg) } : new TextBlock { Text = "拖入空白区域可追加指令", Foreground = EditorTheme.TextSub,
            HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(EditorSpacing.Md), FontSize = 12 };
        _blankDrop.MinHeight = line == 0 ? 180 : 32;
    }
    private void RenderBlock(StackPanel host, IReadOnlyList<XyrWorkflowStep> steps, XyrWorkflowSlot block, ref int line, int depth)
    {
        for (int i = 0; i < steps.Count; i++)
        {
            var step = steps[i]; var slot = block with { Index = i };
            host.Children.Add(BuildRow(step, ++line, slot, depth));
            if (step.Then is null) continue;
            if (_collapsed.Contains(step.Id)) line += CountSteps(step.Then) + CountSteps(step.Else ?? []);
            else
            {
                host.Children.Add(BuildBranch("成立 · THEN", OutputColor, step.Then, new(step.Id, false, 0), ref line, depth + 1));
                host.Children.Add(BuildBranch("否则 · ELSE", BranchColor, step.Else ?? [], new(step.Id, true, 0), ref line, depth + 1));
            }
        }
    }
    private Control BuildBranch(string label, IBrush color, IReadOnlyList<XyrWorkflowStep> steps, XyrWorkflowSlot slot, ref int line, int depth)
    {
        var caption = Text(label); caption.Foreground = color; caption.FontWeight = FontWeight.SemiBold; caption.FontSize = 12;
        var tint = color == OutputColor ? "#F1F7F4" : "#FBF7EC";
        var header = new Border { Height = 22, Child = caption, Background = new SolidColorBrush(Color.Parse(tint)),
            Padding = new Thickness(EditorSpacing.Sm, 0), CornerRadius = new CornerRadius(2) };
        header.Tapped += (_, _) => { _insertion = slot; _rows.Focus(); };
        WireDrop(header, _ => slot);
        var children = new StackPanel { Spacing = EditorSpacing.Xs, Children = { header } };
        RenderBlock(children, steps, slot, ref line, depth);
        return new Border { Child = children, BorderBrush = color, BorderThickness = new Thickness(2, 0, 0, 0),
            Margin = new Thickness(10, 0, 0, 0), Padding = new Thickness(EditorSpacing.Xs, 0, 0, 0) };
    }
    private static int CountSteps(IReadOnlyList<XyrWorkflowStep> steps) => steps.Sum(s =>
        1 + CountSteps(s.Then ?? []) + CountSteps(s.Else ?? []));
    private Control BuildRow(XyrWorkflowStep step, int line, XyrWorkflowSlot slot, int depth)
    {
        var instruction = _registry.Get(step.InstructionId); var row = WorkflowColumns(depth);
        row.Background = Brushes.Transparent;
        var grip = new Border { Background = Brushes.Transparent, Child = WorkflowDots(true) };
        var marker = BuildBreakpointMarker(step.Id); Place(row, marker, 0); Place(row, grip, 1); WireDrag(grip, null, step.Id);
        var index = Text(line.ToString("D2")); index.Foreground = EditorTheme.TextMuted; Place(row, index, 2);
        Place(row, InstructionIcon(step.InstructionId), 3);
        var name = Text(instruction.DisplayName); name.FontSize = 12; if (instruction.ModelInfo is not null || instruction.XysComponents is not null || instruction.Category == XyrTimeEventInstructions.Category) name.Foreground = InstructionColor(instruction.Id); name.FontWeight = FontWeight.SemiBold; name.TextTrimming = TextTrimming.CharacterEllipsis; Place(row, name, 4); WireDrag(name, null, step.Id);
        var border = new Border { Child = row, Height = 30, BorderThickness = new Thickness(1), Padding = new Thickness(EditorSpacing.Md, EditorSpacing.Micro), CornerRadius = new CornerRadius(3) };
        if (instruction.EditorKind == XyrWorkflowEditorKind.Condition) Place(row, BuildCondition(step, line, border), 5);
        else if (instruction.EditorKind is XyrWorkflowEditorKind.Variable or XyrWorkflowEditorKind.Absolute or XyrWorkflowEditorKind.Output) Place(row, BuildAssignment(step, line, border), 5);
        else if (instruction.ModelInfo is null && instruction.XysComponents is null && instruction.Category != XyrTimeEventInstructions.Category)
        {
            var summary = Text(Summary(step, instruction)); summary.TextTrimming = TextTrimming.CharacterEllipsis; Place(row, summary, 5);
        }
        _rowViews[step.Id] = (border, line);
        PaintRow(border, _selected == step.Id);
        if (_selected == step.Id) { _selectedBorder = border; _selectedLine = line; }
        border.Tapped += (_, e) => { if (!IsMarkerSource(e.Source, marker)) Select(step.Id, line, border, !IsInlineSource(e.Source)); };
        border.DoubleTapped += (_, e) => { if (!IsInlineSource(e.Source)) { Select(step.Id, line, border); FocusInspectorField(false); } };
        Place(row, BuildComment(step, line, border), 6);
        AttachRowMenu(row, border, step, instruction.HasBranches, line);
        WireDrop(border, y => y < border.Bounds.Height / 2 ? slot : slot with { Index = slot.Index + 1 });
        if (instruction.XysComponents is not null) return BuildXysRow(row, border, step, instruction, depth);
        return instruction.Category == XyrTimeEventInstructions.Category ? BuildTimeEventRow(row, border, step, instruction, depth) : instruction.ModelInfo is null ? border : BuildModelRow(row, border, step, instruction, depth);
    }
    private static void PaintRow(Border border, bool active)
    { border.Background = active ? EditorTheme.AccentSoft : EditorTheme.PanelBg; border.BorderBrush = active ? EditorTheme.Accent : WorkflowRowBorder; }
    private static bool IsInlineSource(object? source) => source is Visual visual &&
        visual.GetSelfAndVisualAncestors().Any(v => v is TextBox or Button or ComboBox);
    private void Select(Guid id, int line, Border border, bool focus = true)
    {
        if (_selected == id && ReferenceEquals(_selectedBorder, border))
        { _insertion = null; if (focus) _rows.Focus(); LocateSource(); return; }
        if (_selectedBorder is not null) PaintRow(_selectedBorder, false);
        _insertion = null; _selected = id; _selectedLine = line;
        _selectedBorder = border; PaintRow(border, true); RefreshInspector(); if (focus) _rows.Focus(); LocateSource();
    }
}