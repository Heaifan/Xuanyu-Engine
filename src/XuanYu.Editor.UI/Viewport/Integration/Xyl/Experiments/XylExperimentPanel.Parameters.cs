using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private static readonly string[] Modes = ["模型默认", "固定值", "对象属性", "范围扫描", "自定义序列", "均匀随机", "自动匹配"];

    private Control ParameterRow(XylExperimentPair pair, XylModelParameter parameter, XylExperimentInput? input,
        XylExperimentInput effective)
    {
        var row = new Grid { ColumnDefinitions = new("*,100,*,28"), ColumnSpacing = 4, Margin = new Thickness(3, 2) };
        var mode = new ComboBox { ItemsSource = Modes, SelectedIndex = input is null ? 6 : ModeOf(input), MinWidth = 0 };
        var text = new TextBox { Text = InputText(effective, parameter), MinWidth = 0 };
        var properties = _session.State.Objects.SelectMany(o => o.Object.Properties.Where(p => p.Value.IsBoolean == parameter.DefaultValue.IsBoolean)
            .Select(p => (ObjectId: o.Object.Id, PropertyId: p.Id, Label: o.Object.Name + " / " + p.Name))).ToArray();
        var bound = new ComboBox { ItemsSource = properties.Select(p => p.Label).ToArray(), MinWidth = 0 };
        bound.SelectedIndex = effective is XylExperimentInput.Bound b ? Array.FindIndex(properties, p => p.ObjectId == b.ObjectId && p.PropertyId == b.PropertyId) : properties.Length > 0 ? 0 : -1;
        var editor = new Grid(); editor.Children.Add(text); editor.Children.Add(bound);
        var hint = Label(""); editor.Children.Add(hint);
        EditorSelectionStyles.ApplyCombo(mode); EditorSelectionStyles.ApplyCombo(bound);
        void Update()
        {
            bound.IsVisible = mode.SelectedIndex == 2; text.IsVisible = mode.SelectedIndex is 1 or 3 or 4 or 5;
            hint.IsVisible = mode.SelectedIndex is 0 or 6;
            hint.Text = mode.SelectedIndex == 0 ? "默认值 " + XylEditRow.FormatValue(parameter.DefaultValue) : "按名称 / 类型 / 单位匹配";
            text.IsReadOnly = mode.SelectedIndex is 0 or 6;
            if (mode.SelectedIndex == 0) text.Text = XylEditRow.FormatValue(parameter.DefaultValue);
            if (mode.SelectedIndex == 6) text.Text = "自动匹配";
            text.PlaceholderText = mode.SelectedIndex switch { 3 => "起点;终点;步长", 4 => "值;值;值", 5 => "最小;最大", _ => "输入值" };
        }
        void Commit()
        {
            Run(() => Edit(() =>
            {
                if (mode.SelectedIndex == 6) { _session.ResetInput(pair, parameter.Name); return; }
                var source = mode.SelectedIndex == 2
                    ? bound.SelectedIndex >= 0 ? new XylExperimentInput.Bound(properties[bound.SelectedIndex].ObjectId, properties[bound.SelectedIndex].PropertyId)
                        : throw new InvalidOperationException("请选择匹配类型的对象属性。")
                    : ParseInput(mode.SelectedIndex, text.Text ?? "", parameter.DefaultValue.IsBoolean);
                _session.SetInput(pair, parameter.Name, source);
            }));
        }
        mode.SelectionChanged += (_, _) =>
        {
            if (mode.SelectedIndex is 1 or 3 or 4 or 5) text.Text = mode.SelectedIndex == ModeOf(effective)
                ? InputText(effective, parameter) : XylEditRow.FormatValue(parameter.DefaultValue);
            Update();
        };
        text.KeyDown += (_, e) => { if (e.Key == Key.Enter) { Commit(); e.Handled = true; } };
        var label = Label(parameter.Name + (parameter.Unit.Length == 0 ? "" : " / " + parameter.Unit));
        label.Foreground = XylExperimentPalette.Object.Accent; label.FontWeight = FontWeight.SemiBold;
        Place(row, label, 0, 0); Place(row, mode, 0, 1); Place(row, editor, 0, 2);
        Place(row, ExperimentTool("应用", "M3 8 L6 11 L13 4", Commit, true, XylExperimentPalette.Experiment.Accent), 0, 3);
        Update(); return row;
    }
}