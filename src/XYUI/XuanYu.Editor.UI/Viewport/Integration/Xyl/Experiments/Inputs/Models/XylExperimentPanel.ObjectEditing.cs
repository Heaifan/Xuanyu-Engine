using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private Control ObjectPropertyEditor(XylExperimentObjectMaterial material)
    {
        var item = material.Object;
        var body = new StackPanel { Spacing = EditorSpacing.Micro };
        var header = PropertyGrid();
        string[] titles = ["名称", "数值", "类型", "单位", ""];
        for (int i = 0; i < titles.Length; i++) Place(header, Label(titles[i]), 0, i);
        body.Children.Add(header);
        foreach (var property in item.Properties) body.Children.Add(PropertyEditorRow(item.Id, property));
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs };
        tools.Children.Add(ExperimentTool("添加属性", EditorIconPaths.Add, () => ChangeObject(item.Id, d => d.AddProperty(item.Id))));
        tools.Children.Add(ButtonFor("描述", () => EditDescription(item)));
        tools.Children.Add(ButtonFor("编辑实验对象…", () => Run(() => EditObjectCopy(material))));
        body.Children.Add(tools);
        return body;
    }
    private static Grid PropertyGrid() => new() { ColumnDefinitions = new("115,80,100,94,28"), ColumnSpacing = EditorSpacing.Micro };
    private Control PropertyEditorRow(Guid id, XylExperimentProperty p)
    {
        var row = PropertyGrid();
        Place(row, Field(p.Name, value => _session.EditObjectMaterial(id, d => d.EditProperty(id, p.Id, old => old with { Name = value.Trim() }))), 0, 0);
        if (p.Value.IsBoolean)
        {
            var flag = EditorPropertyChoices.Choice(["false", "true"], p.Value.AsBoolean() ? 1 : 0);
            flag.SelectionChanged += (_, _) => { if (flag.SelectedIndex >= 0) ChangeObject(id, d => d.SetValue(id, p.Id, flag.SelectedIndex == 1 ? "true" : "false")); };
            Place(row, flag, 0, 1);
        }
        else Place(row, Field(XylEditRow.FormatValue(p.Value), value => _session.EditObjectMaterial(id, d => d.SetValue(id, p.Id, value))), 0, 1);
        var type = EditorPropertyChoices.Choice(["float64", "boolean"], p.Value.IsBoolean ? 1 : 0);
        type.SelectionChanged += (_, _) => { if (type.SelectedIndex >= 0) ChangeObject(id, d => d.SetType(id, p.Id, type.SelectedIndex == 1)); };
        Place(row, type, 0, 2);
        var unit = EditorPropertyChoices.Button(p.Unit.Length == 0 ? "—" : p.Unit, "选择单位", () => EditPropertyUnit(id, p));
        Place(row, unit, 0, 3);
        Place(row, ExperimentTool("删除属性", "M3 4 H13 M5 4 V14 H11 V4 M6 2 H10",
            () => ChangeObject(id, d => d.RemoveProperty(id, p.Id)), true), 0, 4);
        return new Border { Background = XylExperimentPalette.Zebra, Child = row };
    }
    private void ChangeObject(Guid id, Action<XylObjectEditDocument> edit) => Run(() => Edit(() => _session.EditObjectMaterial(id, edit)));
    private void EditPropertyUnit(Guid id, XylExperimentProperty p)
    {
        var editor = new EditorUnitPicker(p.Unit);
        ExperimentDialog("单位选择", editor, () => ChangeObject(id, d => d.EditProperty(id, p.Id, old => old with { Unit = editor.Value })));
    }
    private void EditDescription(XylExperimentObject item)
    {
        var field = new TextBox { Text = item.Description, AcceptsReturn = true, MinHeight = 80 };
        ExperimentDialog("对象描述", field, () => ChangeObject(item.Id, d => d.Describe(item.Id, field.Text ?? "")));
    }
    private void ExperimentDialog(string title, Control content, Action accept) =>
        (_commands ?? throw new InvalidOperationException("请先打开项目。"))
            .ShowPrompt(title, "修改仅作用于当前实验副本。", content, "应用", accept, this);
}