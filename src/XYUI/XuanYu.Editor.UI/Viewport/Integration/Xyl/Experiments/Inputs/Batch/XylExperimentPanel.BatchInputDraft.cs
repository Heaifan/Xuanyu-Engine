using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Layout;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private sealed record ExperimentBatchField(string Name, CheckBox Apply, Func<XylExperimentInput?> Read);
    private sealed record ExperimentBatchDraft(Control View, IReadOnlyList<ExperimentBatchField> Fields)
    {
        public Dictionary<string, XylExperimentInput?> Read()
        {
            var changes = new Dictionary<string, XylExperimentInput?>(StringComparer.Ordinal);
            foreach (var field in Fields)
            {
                if (field.Apply.IsChecked != true) continue;
                try { changes.Add(field.Name, field.Read()); }
                catch (FormatException error) { throw new FormatException(field.Name + "：" + error.Message, error); }
            }
            return changes;
        }
    }

    private ExperimentBatchDraft BuildBatchDraft(XylExperimentModelEntry item, Guid?[] ids, int reference)
    {
        var body = new StackPanel { Spacing = EditorSpacing.Md };
        var fields = new List<ExperimentBatchField>();
        var pairs = ids.Select(id => new XylExperimentPair(id, item.InstanceId)).ToArray();
        var configured = pairs.Select(p => _session.InputsFor(p)).ToArray();
        var effective = _session.EffectiveInputsFor(pairs[reference]);
        foreach (var parameter in item.Model.Parameters)
        {
            string name = parameter.Name;
            var source = configured[reference].GetValueOrDefault(name);
            var actual = effective.GetValueOrDefault(name, new XylExperimentInput.Default());
            bool mixed = configured.Any(c => !Equals(c.GetValueOrDefault(name), source));
            var apply = new CheckBox { Content = "应用 " + PortName(name, parameter.Unit), IsChecked = !mixed };
            var editor = BuildParameterEditor(parameter, source, actual, compact: true);
            var info = Label("参考来源：" + DescribeInput(actual, parameter));
            info.FontSize = 11;
            var header = new Grid { ColumnDefinitions = new("Auto,*"), ColumnSpacing = EditorSpacing.Sm, Background = XylExperimentPalette.Model.Header };
            info.HorizontalAlignment = HorizontalAlignment.Right;
            Place(header, apply, 0, 0); Place(header, info, 0, 1);
            var section = new StackPanel { Spacing = EditorSpacing.Sm, Children = { header } };
            if (mixed)
            {
                var warning = Label("各对象已有配置不同；默认保留。要统一修改，请勾选本参数。");
                warning.Foreground = XylExperimentPalette.Warning; section.Children.Add(warning);
            }
            section.Children.Add(editor.View);
            body.Children.Add(new Border { BorderBrush = XylExperimentPalette.Model.Border, BorderThickness = new Thickness(1),
                CornerRadius = EditorControlStyles.Radius, Padding = new Thickness(EditorSpacing.Md), Child = section });
            fields.Add(new(name, apply, editor.Read));
        }
        return new(body, fields);
    }
}