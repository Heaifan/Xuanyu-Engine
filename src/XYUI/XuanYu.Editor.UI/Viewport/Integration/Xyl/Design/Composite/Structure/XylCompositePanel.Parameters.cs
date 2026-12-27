using Avalonia.Controls;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylCompositePanel
{
    private void EditInfo()
    {
        RequireSource();
        var name = new TextBox { Text = Definition.Name, MinWidth = 280 };
        var description = new TextBox { Text = Definition.Description };
        _dialog("复合模型信息", new StackPanel { Spacing = EditorSpacing.Sm, Children = { new TextBlock { Text = "名称" }, name, new TextBlock { Text = "描述" }, description } },
            () => Apply(Definition with { Name = name.Text ?? "", Description = description.Text ?? "" }));
    }
    private void BuildParameters()
    {
        var body = new StackPanel();
        for (int i = 0; i < Definition.Parameters.Count; i++)
        {
            var p = Definition.Parameters[i];
            body.Children.Add(Selectable(["parameters", i.ToString()], Row($"{p.Name}  ·  {XylEditRow.FormatValue(p.DefaultValue)}  {p.Unit}",
                Button("编辑", () => EditParameter(p)), Button("删除", () => RemoveParameter(p.Name)))));
        }
        _rows.Children.Add(Section("复合模型输入参数", Button("添加参数", () => EditParameter(null)), body));
    }
    private void RemoveParameter(string name)
    { RequireSource(); Apply(Definition with { Parameters = Definition.Parameters.Where(p => p.Name != name).ToArray() }); }
    private void EditParameter(XylModelParameter? original)
    {
        RequireSource();
        var p = original ?? new XylModelParameter(NextName("p"), XylValue.FromNumber(0));
        var name = new TextBox { Text = p.Name, MinWidth = 280 };
        var type = EditorPropertyChoices.Choice(["float64", "boolean"], p.DefaultValue.IsBoolean ? 1 : 0);
        var value = new TextBox { Text = XylEditRow.FormatValue(p.DefaultValue) };
        var truth = EditorPropertyChoices.Choice(["false", "true"], p.DefaultValue.IsBoolean && p.DefaultValue.AsBoolean() ? 1 : 0);
        value.IsVisible = !p.DefaultValue.IsBoolean; truth.IsVisible = p.DefaultValue.IsBoolean;
        type.SelectionChanged += (_, _) => { value.IsVisible = type.SelectedIndex == 0; truth.IsVisible = !value.IsVisible; if (value.IsVisible && bool.TryParse(value.Text, out _)) value.Text = "0"; };
        var units = new EditorUnitPicker(p.Unit); var description = new TextBox { Text = p.Description };
        var unitRow = new Expander { Header = "选择 / 自定义单位", Content = units };
        units.ConfirmRequested += () => unitRow.IsExpanded = false;
        var body = new StackPanel { Spacing = EditorSpacing.Xs, Children = { new TextBlock { Text = "标识符" }, name,
            new TextBlock { Text = "类型" }, type, new TextBlock { Text = "默认值" }, value, truth, unitRow,
            new TextBlock { Text = "描述" }, description } };
        _dialog("输入参数", body, () =>
        {
            string text = type.SelectedIndex == 0 ? value.Text ?? "" : truth.SelectedIndex == 1 ? "true" : "false";
            var next = new XylModelTableRow(name.Text ?? "", text, units.Value, description.Text ?? "").ToParameter();
            if (next.DefaultValue.IsBoolean != (type.SelectedIndex == 1)) throw new FormatException("默认值与所选类型不匹配。");
            var items = Definition.Parameters.ToList();
            if (original is null) items.Add(next); else items[items.FindIndex(x => x.Name == original.Name)] = next;
            Apply(Definition with { Parameters = items.ToArray() });
        });
    }
    private string NextName(string prefix)
    {
        var names = Definition.Parameters.Select(p => p.Name).Concat(Definition.Outputs.Select(o => o.Name)).ToHashSet(StringComparer.Ordinal);
        int i = 1; while (names.Contains(prefix + i)) i++;
        return prefix + i;
    }
}