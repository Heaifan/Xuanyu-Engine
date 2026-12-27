using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private Control BuildModelInput(Guid id, XyrWorkflowParameter parameter, TextBox box, Action apply)
    {
        var variables = _draft.AvailableVariables(id);
        string[] modeNames = ["模型默认值", "固定值", "工作流变量", "数学表达式"];
        var modes = InlineBox("");
        bool updating = false;
        var root = new StackPanel { Spacing = EditorSpacing.Xs };
        root.Children.Add(InspectorField("绑定方式", XyrWorkflowChoice.BuildSelection(modes, () =>
            modeNames.Select((label, index) => (label, (Action)(() => ChangeMode(index)))))));
        var expression = new Grid { ColumnDefinitions = new("26,*"), ColumnSpacing = EditorSpacing.Xs };
        expression.Children.Add(FormulaButton(() => OpenFormula(id, box.Text ?? "", parameter.ExpectedBoolean,
            value => { box.Text = value; Run(apply); })));
        Place(expression, XyrWorkflowChoice.Build(box, () => _draft.AvailableVariables(id), () => { }), 1);
        root.Children.Add(InspectorField("输入绑定", expression));
        ToolTip.SetTip(box, parameter.Help);
        void ReflectMode()
        {
            updating = true;
            modes.Text = modeNames[ModelInputMode(box.Text ?? "", parameter, variables)];
            updating = false;
        }
        ReflectMode();
        box.TextChanged += (_, _) => { if (!updating) ReflectMode(); };
        void ChangeMode(int mode)
        {
            if (updating) return;
            updating = true;
            try
            {
                modes.Text = modeNames[mode];
                switch (mode)
                {
                    case 0: box.Text = parameter.DefaultValue; break;
                    case 1:
                        if (!IsModelConstant(box.Text ?? "", parameter.ExpectedBoolean == true)) box.Text = parameter.DefaultValue;
                        box.Focus(); break;
                    case 2:
                        if (variables.Count == 0)
                        {
                            Notice("当前步骤之前没有可用变量，请使用默认值或表达式。");
                            modes.Text = modeNames[ModelInputMode(box.Text ?? "", parameter, variables)]; break;
                        }
                        if (!variables.Contains(box.Text ?? "", StringComparer.Ordinal)) box.Text = variables[0];
                        box.Focus(); break;
                    case 3: box.Focus(); break;
                }
            }
            finally { updating = false; }
        }
        // JSON 只保存表达式；选择方式是编辑辅助，不增加绑定协议。
        root.Children.Add(Hint("默认值写入当前数值；变量可从下拉选择，fx 编辑表达式。"));
        return root;
    }

    private static int ModelInputMode(string source, XyrWorkflowParameter parameter, IReadOnlyList<string> variables) =>
        source == parameter.DefaultValue ? 0 : IsModelConstant(source, parameter.ExpectedBoolean == true) ? 1 :
            variables.Contains(source, StringComparer.Ordinal) ? 2 : 3;

    private static bool IsModelConstant(string source, bool boolean) => boolean ? source is "true" or "false" :
        double.TryParse(source, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) && double.IsFinite(value);
}