using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private void RefreshInspector()
    {
        _inspector.Children.Clear(); _firstInspectorField = _commentField = null;
        if (_selected is not Guid id)
        { _inspector.Children.Add(EditorInspectorStyles.Empty("请选择指令")); return; }
        var step = _draft.Find(id).Step; var instruction = _registry.Get(step.InstructionId);
        var heading = new Grid { ColumnDefinitions = new("22,*,Auto"), ColumnSpacing = 6, Height = 28 };
        heading.Children.Add(InstructionIcon(instruction.Id));
        var title = Text(instruction.DisplayName); if (instruction.ModelInfo is not null || instruction.XysComponents is not null || instruction.Category == XyrTimeEventInstructions.Category) title.Foreground = InstructionColor(instruction.Id); title.FontWeight = FontWeight.SemiBold; Place(heading, title, 1);
        var code = Text($"{_selectedLine:D2} / {(instruction.Category == "数学模型" ? "XYL" : instruction.Id)}");
        ToolTip.SetTip(code, instruction.Id); code.Foreground = EditorTheme.TextSub; code.FontSize = 11;
        Place(heading, code, 2);
        _inspector.Children.Add(new Border { Child = heading, Padding = new Thickness(8, 4), Background = EditorTheme.PanelHeaderBg });
        if (instruction.ModelInfo is not null)
        { BuildModelInspector(step, instruction); return; }
        if (instruction.XysComponents is not null)
        { BuildXysInspector(step, instruction); return; }
        var fields = new Dictionary<string, TextBox>(StringComparer.Ordinal);
        var comment = new TextBox { Text = step.Comment ?? "", PlaceholderText = "可选" };
        var parameters = new StackPanel { Spacing = EditorSpacing.InspectorRowGap, Margin = new Thickness(EditorSpacing.InspectorPadding, EditorSpacing.Xs) };
        foreach (var parameter in instruction.Parameters)
        {
            var box = new TextBox { Text = step.Arguments[parameter.Id], Height = 28 };
            _firstInspectorField ??= box; fields.Add(parameter.Id, box);
            bool expression = parameter.Kind == XyrWorkflowParameterKind.Expression;
            bool condition = parameter.ExpectedBoolean == true;
            Control value = instruction.Category == XyrTimeEventInstructions.Category && !expression && !instruction.IsVariableTarget(parameter) ? box : expression ? InspectorExpression(box, id, condition, () =>
            { OpenFormula(id, box.Text ?? "", parameter.ExpectedBoolean, result => { box.Text = result; Apply(); }); }, async () =>
            {
                var result = await OpenConditionDialog(box.Text ?? "", _selectedLine, id);
                if (result is not null) { box.Text = result; Run(Apply); }
            }) : XyrWorkflowChoice.Build(box, () => _draft.AssignedNames(step.InstructionId), () => Run(Apply),
                instruction.WritesVariable ? "＋ 新建变量" : "＋ 新建输出名称");
            value = NumericTimeEventPort(instruction, parameter, box, value, null);
            ToolTip.SetTip(box, parameter.Help + " 默认值为 " + parameter.DefaultValue);
            parameters.Children.Add(InspectorField(parameter.DisplayName, value));
        }
        _commentField = comment; parameters.Children.Add(InspectorField("注释", comment));
        void Apply()
        {
            _draft.SetDetails(id, fields.ToDictionary(p => p.Key, p => p.Value.Text ?? "", StringComparer.Ordinal), comment.Text);
            RefreshEditor(); Notice("已应用指令参数。");
        }
        var apply = new Button { HorizontalAlignment = HorizontalAlignment.Right };
        EditorToolStyles.Configure(apply, "应用", "M1 1H15V15H1Z M4 8L7 11L12 5");
        apply.Click += (_, _) => Run(Apply); parameters.Children.Add(apply);
        foreach (var box in fields.Values.Append(comment)) box.KeyDown += (_, e) =>
        { if (e.Key == Key.Enter) { e.Handled = true; Run(Apply); } };
        parameters.Children.Add(Hint("Enter 或应用确认；注释不参与计算。"));
        _inspector.Children.Add(InspectorGroup("参数", parameters));
        var description = new TextBlock { Text = instruction.Description, Foreground = EditorTheme.TextSub,
            TextWrapping = TextWrapping.Wrap, FontSize = 12, Margin = new Thickness(EditorSpacing.InspectorPadding, EditorSpacing.Xs) };
        _inspector.Children.Add(InspectorGroup("说明", description));
    }

    private static Control InspectorField(string label, Control value)
    {
        var row = EditorInspectorRows.Create(label, height: 28);
        Place(row, value, 1); return row;
    }

    private Control InspectorExpression(TextBox box, Guid id, bool condition, Action formula, Func<Task> configure)
    {
        box.PlaceholderText = "XYL 表达式";
        var row = new Grid { ColumnDefinitions = new("26,*"), ColumnSpacing = 4 };
        row.Children.Add(FormulaButton(formula));
        Place(row, XyrWorkflowChoice.Build(box, () => _draft.AvailableVariables(id), () => { }), 1);
        if (!condition) return row;
        var edit = new Button { Content = WorkflowGlyph("M3 13L4 9L11 2L14 5L7 12Z", 16), Width = 28 };
        TopToolRow.StyleButton(edit); edit.Padding = new Thickness(0); edit.MinWidth = 0;
        ToolTip.SetTip(edit, "配置条件"); edit.Click += async (_, _) => await configure();
        row.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(28))); Place(row, edit, 2); return row;
    }

    private static Control InspectorGroup(string title, Control body)
    {
        var arrow = EditorInspectorStyles.Arrow();
        EditorInspectorStyles.SetArrow(arrow, body.IsVisible);
        var heading = EditorInspectorStyles.Heading(title, arrow);
        heading.Click += (_, _) =>
        {
            body.IsVisible = !body.IsVisible;
            EditorInspectorStyles.SetArrow(arrow, body.IsVisible);
        };
        return new StackPanel { Children = { heading, body } };
    }
}