using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private (Control View, Func<XylExperimentInput?> Read) BuildInputFields(XylModelParameter parameter, XylExperimentInput effective, int mode, bool compact = false)
    {
        var initial = parameter.DefaultValue;
        switch (mode)
        {
            case 0: return (Label("模型默认值：" + XylEditRow.FormatValue(initial) + "。不读取对象属性。"), () => new XylExperimentInput.Default());
            case 1:
                var fixedField = SingleValueField("固定值", "每次实验都使用这个值。", effective is XylExperimentInput.Fixed f ? f.Value : initial);
                return (fixedField.View, () => new XylExperimentInput.Fixed(fixedField.Read()));
            case 2: return BoundInputFields(parameter, effective);
            case 3: return RangeInputFields(initial.AsNumber(), effective as XylExperimentInput.Range, compact);
            case 4:
                var sequence = new ExperimentSequenceFields(effective is XylExperimentInput.Sequence s ? s.Values : [initial], initial);
                return (sequence.View, () => new XylExperimentInput.Sequence(sequence.Read()));
            case 5: return RandomInputFields(initial.AsNumber(), effective as XylExperimentInput.Uniform, compact);
            default: return (Label("按名称、类型和单位自动匹配当前对象属性；无匹配时使用模型默认值。"), () => null);
        }
    }

    private (Control View, Func<XylExperimentInput?> Read) BoundInputFields(XylModelParameter parameter, XylExperimentInput effective)
    {
        var properties = _session.State.Objects.SelectMany(o => o.Object.Properties.Where(p => p.Value.IsBoolean == parameter.DefaultValue.IsBoolean)
            .Select(p => (ObjectId: o.Object.Id, PropertyId: p.Id, Label: o.Object.Name + " / " + p.Name))).ToArray();
        var choice = new ComboBox { ItemsSource = properties.Select(p => p.Label).ToArray(), HorizontalAlignment = HorizontalAlignment.Stretch };
        choice.SelectedIndex = effective is XylExperimentInput.Bound b ? Array.FindIndex(properties, p => p.ObjectId == b.ObjectId && p.PropertyId == b.PropertyId) : properties.Length > 0 ? 0 : -1;
        EditorSelectionStyles.ApplyCombo(choice);
        var view = FieldSection("对象属性", "选择一个同类型属性；实验从该属性读取数值。", choice);
        return (view, () => choice.SelectedIndex >= 0 ? new XylExperimentInput.Bound(properties[choice.SelectedIndex].ObjectId, properties[choice.SelectedIndex].PropertyId)
            : throw new InvalidOperationException("请选择匹配类型的对象属性。"));
    }

    private static (Control View, Func<XylExperimentInput?> Read) RangeInputFields(double initial, XylExperimentInput.Range? range, bool compact)
    {
        var start = NumericValueField("起点", compact ? "" : "第一个扫描值。", range?.Start ?? initial);
        var end = NumericValueField("终点", compact ? "" : "扫描不得越过的边界；步长恰好整除时包含终点。", range?.End ?? initial);
        var step = NumericValueField("步长", compact ? "" : "相邻扫描值的差；递增为正，递减为负，不得为 0。", range?.Step ?? 1);
        var view = InputFieldsLayout(compact, "起点：首个值；终点：结束边界；步长：相邻差值，递增为正、递减为负且非零。",
            start.View, end.View, step.View);
        return (view, () =>
        {
            double a = start.Read(), b = end.Read(), d = step.Read();
            double intervals = (b - a) / d;
            if (d == 0 || !double.IsFinite(intervals) || intervals < 0) throw new FormatException("步长不能为 0，方向须与起点、终点一致，且扫描范围须有效。");
            return new XylExperimentInput.Range(a, b, d);
        });
    }

    private static (Control View, Func<XylExperimentInput?> Read) RandomInputFields(double initial, XylExperimentInput.Uniform? uniform, bool compact)
    {
        var min = NumericValueField("最小值", compact ? "" : "随机数的下界。", uniform?.Minimum ?? initial);
        var max = NumericValueField("最大值", compact ? "" : "随机数的上界，不得小于最小值。", uniform?.Maximum ?? initial);
        var view = InputFieldsLayout(compact, "最小值、最大值为采样上下界；每次重复取样一次。", min.View, max.View);
        return (view, () =>
        {
            double a = min.Read(), b = max.Read();
            if (b < a || !double.IsFinite(b - a)) throw new FormatException("最大值不得小于最小值，且随机范围须有效。");
            return new XylExperimentInput.Uniform(a, b);
        });
    }
    private static Control InputFieldsLayout(bool compact, string help, params Control[] fields)
    {
        var body = new StackPanel { Spacing = 5 };
        if (compact)
        {
            var row = new Grid { ColumnDefinitions = new(string.Join(",", fields.Select(_ => "*"))), ColumnSpacing = 8 };
            for (int i = 0; i < fields.Length; i++) Place(row, fields[i], 0, i);
            body.Children.Add(row);
        }
        else foreach (var field in fields) body.Children.Add(field);
        var hint = Label(help); hint.FontSize = 11; body.Children.Add(hint);
        return body;
    }
}