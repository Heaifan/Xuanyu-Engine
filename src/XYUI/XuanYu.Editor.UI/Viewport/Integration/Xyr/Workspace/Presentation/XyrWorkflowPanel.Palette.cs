using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private void RefreshPalette()
    {
        _palette.Children.Clear(); string query = _search.Text?.Trim() ?? "";
        var matches = _registry.Instructions.Where(i => i.DisplayName.Contains(query, StringComparison.OrdinalIgnoreCase)
            || i.Id.Contains(query, StringComparison.OrdinalIgnoreCase) || i.Category.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
        _paletteCount.Text = $"{matches.Length} 项指令";
        foreach (var group in matches.GroupBy(i => i.Category))
        {
            string category = group.Key; bool expanded = !_collapsedCategories.Contains(category);
            var header = new Button { Margin = new Thickness(0, EditorSpacing.Sm, 0, 0) };
            EditorContainerLayout.ConfigureFoldHeader(header);
            header.Content = EditorContainerLayout.FoldCaption(category, expanded);
            header.Click += (_, _) =>
            { if (!_collapsedCategories.Add(category)) _collapsedCategories.Remove(category); RefreshPalette(); };
            _palette.Children.Add(header);
            if (!expanded) continue;
            foreach (var instruction in group)
            {
                var content = new Grid { ColumnDefinitions = new("16,16,*,Auto"), ColumnSpacing = EditorSpacing.Sm };
                content.Children.Add(WorkflowDots(true)); Place(content, InstructionIcon(instruction.Id), 1);
                var title = Text(instruction.DisplayName); title.FontWeight = FontWeight.SemiBold;
                title.Foreground = InstructionColor(instruction.Id); Place(content, title, 2);
                var code = Text(instruction.Category == "数学模型" ? "XYL" : instruction.Id); code.FontSize = 11; code.Foreground = EditorTheme.TextSub; Place(content, code, 3);
                if (instruction.ModelInfo is { } model)
                {
                    title.TextTrimming = TextTrimming.CharacterEllipsis;
                    content.RowDefinitions = new("Auto,Auto,Auto");
                    var formula = Text(model.FormulaSummary); formula.FontSize = 11;
                    formula.TextTrimming = TextTrimming.CharacterEllipsis; formula.Foreground = ModelColor;
                    Grid.SetRow(formula, 1); Grid.SetColumnSpan(formula, 2); Place(content, formula, 2);
                    var ports = Hint($"{model.Inputs.Count} 输入 / {model.Outputs.Count} 输出");
                    Grid.SetRow(ports, 2); Grid.SetColumnSpan(ports, 2); Place(content, ports, 2);
                }
                var row = new Border { Background = EditorTheme.PanelBg, CornerRadius = new CornerRadius(3),
                    BorderBrush = WorkflowRowBorder, BorderThickness = new Thickness(1), Height = instruction.ModelInfo is null ? 34 : 66,
                    Margin = new Thickness(0, EditorSpacing.Micro, 0, 0), Padding = new Thickness(EditorSpacing.Md, EditorSpacing.Micro), Child = content };
                row.PointerEntered += (_, _) => { row.Background = EditorTheme.Hover; row.BorderBrush = InstructionColor(instruction.Id); };
                row.PointerExited += (_, _) => { row.Background = EditorTheme.PanelBg; row.BorderBrush = WorkflowRowBorder; };
                ToolTip.SetTip(row, instruction.ModelInfo is { } info ?
                    $"{instruction.DisplayName}\n{info.AssetPath}\n{instruction.Id}\n{info.FormulaSummary}\n拖动或双击添加。" :
                    instruction.Id + "\n" + instruction.Description + "；拖动或双击添加。");
                row.DoubleTapped += (_, _) => Run(() => Insert(instruction, Target()));
                WireDrag(row, instruction.Id, null); _palette.Children.Add(row);
            }
        }
        if (matches.Length == 0) _palette.Children.Add(Hint("没有匹配的指令。"));
    }
}