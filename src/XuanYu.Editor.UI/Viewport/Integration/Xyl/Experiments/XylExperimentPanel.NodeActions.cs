using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private void RenameNodeMaterial((bool Model, Guid Id) key, string name)
    {
        var field = new TextBox { Text = name };
        ExperimentDialog("重命名实验材料", field, () => Edit(() =>
        {
            if (key.Model) _session.RenameModel(key.Id, field.Text ?? "");
            else _session.RenameObject(key.Id, field.Text ?? "");
        }));
    }

    private void EditNodeProperty(Guid id, XylExperimentProperty property)
    {
        var field = new TextBox { Text = XylEditRow.FormatValue(property.Value), MinWidth = 240 };
        var choice = EditorPropertyChoices.Choice(["false", "true"], property.Value.IsBoolean && property.Value.AsBoolean() ? 1 : 0);
        ExperimentDialog("实验属性 · " + property.Name, property.Value.IsBoolean ? choice : field, () =>
            Edit(() => _session.EditObjectMaterial(id, d => d.SetValue(id, property.Id,
                property.Value.IsBoolean ? (choice.SelectedIndex == 1 ? "true" : "false") : field.Text ?? ""))));
    }

    private void EditNodeInput(XylExperimentModelEntry item, XylModelParameter parameter)
    {
        var commands = _commands ?? throw new InvalidOperationException("请先打开项目。");
        var objects = _session.State.Objects;
        Guid?[] ids = objects.Length == 0 ? [null] : objects.Select(o => (Guid?)o.Object.Id).ToArray();
        var choice = new ComboBox { ItemsSource = objects.Length == 0 ? new[] { "无对象" } : objects.Select(o => o.Object.Name).ToArray(),
            SelectedIndex = Math.Max(0, Array.IndexOf(ids, _inputObjects.GetValueOrDefault(item.InstanceId))), MinWidth = 0 };
        EditorSelectionStyles.ApplyCombo(choice);
        choice.HorizontalAlignment = HorizontalAlignment.Stretch;
        var body = new StackPanel { MaxWidth = 320, Margin = new Thickness(8, 4), Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Stretch, Children = { Label("当前对象 · 仅修改该组合"), choice } };
        var details = new StackPanel { Spacing = 4 }; body.Children.Add(details);
        void Render()
        {
            if (choice.SelectedIndex < 0) return;
            var pair = new XylExperimentPair(ids[choice.SelectedIndex], item.InstanceId);
            _inputObjects[item.InstanceId] = pair.ObjectId;
            var configured = _session.InputsFor(pair);
            var source = _session.EffectiveInputsFor(pair).GetValueOrDefault(parameter.Name, new XylExperimentInput.Default());
            details.Children.Clear();
            var origin = Label("当前来源：" + DescribeInput(source, parameter) +
                MatchReason(pair, parameter, configured.ContainsKey(parameter.Name), source));
            origin.Foreground = EditorTheme.TextMain;
            details.Children.Add(origin);
            details.Children.Add(ParameterRow(pair, parameter, configured.GetValueOrDefault(parameter.Name), source, Render, stacked: true));
        }
        choice.SelectionChanged += (_, _) => Render(); Render();
        commands.ShowPrompt("实验输入 · " + item.Name + " / " + parameter.Name, "点击“应用输入”即时保存，关闭返回画布。",
            body, "关闭", () => { }, this);
    }
}