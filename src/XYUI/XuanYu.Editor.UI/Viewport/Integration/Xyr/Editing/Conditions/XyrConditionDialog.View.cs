using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrConditionDialog
{
    private Control BuildContent()
    {
        TopToolRow.StyleButton(_visual); TopToolRow.StyleButton(_free);
        EditorSelectionStyles.ApplyCombo(_relation); _relation.HorizontalAlignment = HorizontalAlignment.Stretch;
        _left.Height = _right.Height = _relation.Height = 32;
        var modes = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Children = { _visual, _free } };
        var preview = new Border { Background = EditorTheme.PanelHeaderBg, Padding = new Thickness(12, 6),
            Height = 54, CornerRadius = new CornerRadius(3), Child = new StackPanel { Spacing = 4,
                Children = { Caption("最终表达式"), _preview } } };
        var cancel = new Button { Content = "取消", Width = 72 }; TopToolRow.StyleButton(cancel);
        var confirm = new Button { Content = "确定", Width = 72 }; TopToolRow.StyleButton(confirm); EditorToolStyles.Paint(confirm, true);
        cancel.Click += (_, _) => Close(null); confirm.Click += (_, _) => Confirm();
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right, Children = { cancel, confirm } };
        var body = new Grid { RowDefinitions = new("Auto,*,Auto,Auto,Auto"), RowSpacing = 8, Margin = new Thickness(16) };
        body.Children.Add(modes); AddRow(body, _host, 1); AddRow(body, preview, 2);
        AddRow(body, _error, 3); AddRow(body, actions, 4); return body;
    }

    private Control BuildVisualFields()
    {
        var fields = new Grid { ColumnDefinitions = new("*,149,*"), ColumnSpacing = 16 };
        fields.Children.Add(Field("左侧值 / 表达式", XyrWorkflowChoice.Build(_left, () => _variables, UpdatePreview)));
        var relation = Field("比较关系", _relation); Grid.SetColumn(relation, 1); fields.Children.Add(relation);
        var right = Field("右侧值 / 表达式", XyrWorkflowChoice.Build(_right, () => _variables, UpdatePreview)); Grid.SetColumn(right, 2); fields.Children.Add(right);
        return new StackPanel { Spacing = 10, Children = { fields, Caption("左右值均支持常量、变量及 XYL 表达式。") } };
    }

    private Control BuildFreeFields()
    {
        _expression.Height = 64;
        return new StackPanel { Spacing = 6, Children = { Field("条件表达式", _expression),
            Caption("适用于复合条件；不强制拆回可视化字段。") } };
    }

    private static Control Field(string label, Control field) => new StackPanel { Spacing = 6, Children = { Caption(label), field } };
    private static TextBlock Caption(string text) => new() { Text = text, FontSize = 12, Foreground = EditorTheme.TextSub,
        TextWrapping = TextWrapping.Wrap };
    private static void AddRow(Grid grid, Control control, int row)
    { Grid.SetRow(control, row); grid.Children.Add(control); }
}