using System.Text.Json;
using System.Text.Encodings.Web;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI.Right;

public sealed partial class RightPreviewInspector
{
    private static readonly JsonSerializerOptions XysFieldJson = new()
    { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private Control CreateXysGroups(Guid id)
    {
        var components = _scene.World.GetXysComponents(id);
        if (components.Count == 0) return EditorInspectorStyles.Empty("此实体没有 XYS 组件");
        var groups = new List<Control>(components.Count);
        foreach (var component in components)
        {
            var group = CreateGroup("实例属性 · " + component.Name);
            foreach (var field in component.Fields.Values)
                group.AddControl(CreateXysFieldRow(id, component, field));
            groups.Add(group);
        }
        return EditorInspectorStyles.GroupStack(groups.ToArray());
    }

    private Control CreateXysFieldRow(Guid id, XysComponent component, XysField field)
    {
        var current = XysSceneValueCodec.Encode(_scene.World.ReadXysField(id, component, field));
        var row = new Grid { ColumnDefinitions = new("74,*"), ColumnSpacing = EditorSpacing.Xs };
        var name = new TextBlock { Text = field.Name, VerticalAlignment = VerticalAlignment.Center,
            Classes = { EditorDisplayStyles.HintClass }, TextTrimming = TextTrimming.CharacterEllipsis };
        ToolTip.SetTip(name, field.Name + " · " + field.Id);
        row.Children.Add(name);
        var error = new TextBlock { IsVisible = false, TextWrapping = TextWrapping.Wrap, FontSize = 11 };
        var panel = new StackPanel { Margin = new Thickness(EditorSpacing.Md, EditorSpacing.Micro), Children = { row, error } };
        if (field.Type.ValueType == typeof(bool))
        {
            var check = new CheckBox { IsChecked = current.GetBoolean() };
            check.Click += (_, _) =>
            {
                string? message = _scene.EditXysField(id, component, field, check.IsChecked == true ? "true" : "false");
                error.Text = message; error.IsVisible = message is not null;
            };
            Grid.SetColumn(check, 1); row.Children.Add(check);
            return panel;
        }
        var input = new TextBox { Text = JsonSerializer.Serialize(current, XysFieldJson), FontSize = 12 };
        ToolTip.SetTip(input, "输入 XYS 属性值，Enter 提交，Esc 恢复。字符串需使用双引号。");
        void Restore()
        {
            var value = XysSceneValueCodec.Encode(_scene.World.ReadXysField(id, component, field));
            input.Text = JsonSerializer.Serialize(value, XysFieldJson);
            error.IsVisible = false;
        }
        input.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { Restore(); e.Handled = true; return; }
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            string? message = _scene.EditXysField(id, component, field, input.Text ?? "");
            if (message is null) Restore();
            else { error.Text = message; error.IsVisible = true; }
        };
        Grid.SetColumn(input, 1); row.Children.Add(input);
        return panel;
    }
}