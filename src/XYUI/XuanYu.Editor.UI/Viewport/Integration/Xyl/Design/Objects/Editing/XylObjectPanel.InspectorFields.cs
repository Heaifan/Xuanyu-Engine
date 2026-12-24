using Avalonia.Controls;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel
{
    private static TextBlock DetailText(string text)
    { var label = Detail(); label.Text = text; return label; }

    private Control EditableFields(Guid id, Guid? property)
    {
        var name = Field(id, property, "name", () => property is Guid p ? _objects.GetProperty(id, p).Name : _objects.Get(id).Name,
            text => { if (property is Guid key) _objects.EditProperty(id, key, p => p with { Name = text }); else _objects.Rename(id, text); }, inspector: true);
        if (property is not Guid prop) return Group("编辑对象", Row("名称", name));
        var current = _objects.GetProperty(id, prop);
        Control value = PropertyValueField(id, prop, current, inspector: true);
        var unit = Field(id, prop, "unit", () => _objects.GetProperty(id, prop).Unit,
            text => _objects.EditProperty(id, prop, p => p with { Unit = text }), inspector: true);
        var type = new ComboBox { ItemsSource = new[] { "float64", "boolean" },
            SelectedIndex = current.Value.IsBoolean ? 1 : 0 };
        EditorSelectionStyles.ApplyCombo(type);
        type.SelectionChanged += (_, _) => Run(() =>
        {
            RequireObjectClean(); _objects.SetType(id, prop, type.SelectedIndex == 1);
            ObjectChanged(id); RenderRows(); Inspect();
        });
        return Group("编辑属性", Row("名称", name), Row("类型", type), Row("数值", value), Row("单位", unit));
    }
    private Control PropertyValueField(Guid id, Guid prop, XylExperimentProperty current, bool inspector = false)
    {
        if (current.Value.IsBoolean)
        {
            var flag = new CheckBox { IsChecked = current.Value.AsBoolean() };
            flag.IsCheckedChanged += (_, _) => Run(() =>
            {
                RequireObjectClean(); RequireEditable(id);
                _objects.SetValue(id, prop, flag.IsChecked == true ? "true" : "false");
                ObjectChanged(id); RenderRows(); Inspect(); LocateObjectField(id, prop, "value");
            });
            return flag;
        }
        Action? commitValue = null;
        var input = Field(id, prop, "value", () => XylEditRow.FormatValue(_objects.GetProperty(id, prop).Value),
            text => _objects.SetValue(id, prop, text), inspector: inspector, bindCommit: commit => commitValue = commit);
        void Adjust(double direction) => EditorNumericSteps.Double(input, .1, direction);
        void Commit() => Run(() => commitValue?.Invoke());
        if (inspector) return EditorNumericInput.Wrap(input, Adjust, current.Unit, Commit);
        EditorNumericGesture.Attach(input, Adjust, Commit);
        return input;
    }
}
