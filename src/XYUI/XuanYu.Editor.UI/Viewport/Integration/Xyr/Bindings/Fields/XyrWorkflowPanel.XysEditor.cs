using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Runtime;
using XuanYu.Editor.Xyr;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private sealed record XysOption(string Id, string Label, string Detail)
    { public override string ToString() => Label; }

    private Control BuildXysEditor(XyrWorkflowStep step, XyrWorkflowInstruction instruction, bool inspector, Action changed)
    {
        var args = step.Arguments; var body = new StackPanel { Spacing = EditorSpacing.Xs };
        var world = _world(); var catalog = instruction.XysComponents!;
        var entities = _entities().OrderBy(e => e.Name, StringComparer.Ordinal).ThenBy(e => e.Id).ToArray();
        var entity = FieldPicker(entities.Select(e => new XysOption(e.Id.ToString("D"), e.Name, e.Id.ToString("D"))),
            args["entity"], "选择场景实体", value => ChangeXysTarget(step.Id, "entity", value));
        var components = Guid.TryParse(args["entity"], out var id) && entities.Any(e => e.Id == id)
            ? XyrXysFieldSelection.Components(world, id, catalog) : Array.Empty<XysComponent>();
        var available = components;
        var component = FieldPicker(available.Select(c => new XysOption(c.Schema.Id, c.Name, c.Schema.Id)),
            args["component"], "选择组件", value => ChangeXysTarget(step.Id, "component", value));
        var scene = available.FirstOrDefault(c => c.Schema.Id == args["component"]);
        var fields = scene is null ? Array.Empty<XysField>() : XyrXysFieldSelection.Fields(scene, catalog);
        var field = FieldPicker(fields.Select(f => new XysOption(f.Id, f.Name, $"{XysTypeName(f)} · {f.Id}")),
            args["field"], "选择属性", value => ChangeXysTarget(step.Id, "field", value));
        body.Children.Add(inspector ? InspectorField("实体", entity) : BindingRow(BindingName("实体"), null, null, entity));
        body.Children.Add(inspector ? InspectorField("组件", component) : BindingRow(BindingName("组件"), null, null, component));
        body.Children.Add(inspector ? InspectorField("字段", field) : BindingRow(BindingName("字段"), null, null, field));
        var selected = fields.FirstOrDefault(f => f.Id == args["field"]);
        body.Children.Add(BuildXysValue(step, instruction, selected, inspector, changed));
        if (inspector && selected is not null)
        {
            body.Children.Add(ModelReadOnly("字段类型", XysTypeName(selected)));
            body.Children.Add(ModelReadOnly("属性 ID", selected.Id));
        }
        if (selected is null) body.Children.Add(Hint("请选择有效绑定；未配置或已失效的 ID 不会自动替换。"));
        return body;
    }

    private void ChangeXysTarget(Guid id, string key, string value)
    {
        RequireDiagnosticIdle(); FlushInline(); RequireSourceClean();
        var args = new Dictionary<string, string>(_draft.Find(id).Step.Arguments, StringComparer.Ordinal);
        args[key] = value;
        if (key == "entity") args["component"] = "";
        if (key is "entity" or "component") args["field"] = "";
        _draft.SetArguments(id, args);
        if (_rowViews.TryGetValue(id, out var view)) Select(id, view.Item2, view.Item1, false);
        RefreshEditor();
    }

    private Control FieldPicker(IEnumerable<XysOption> options, string current, string placeholder, Action<string> change)
    {
        var values = options.GroupBy(o => o.Label, StringComparer.Ordinal)
            .SelectMany(group => group.Count() == 1 ? group :
                group.Select(o => o with { Label = $"{o.Label} · {o.Id}" })).ToArray();
        var selected = values.FirstOrDefault(o => o.Id == current);
        var box = InlineBox(selected?.Label ?? "");
        box.PlaceholderText = current.Length == 0 ? placeholder : "绑定不可用";
        ToolTip.SetTip(box, selected?.Detail ?? (current.Length == 0 ? placeholder : current));
        return XyrWorkflowChoice.BuildSelection(box, () => values.Select(option =>
            (option.Label, (string?)option.Detail, (Action)(() => { if (option.Id != current) Run(() => change(option.Id)); }))));
    }

    private static string XysTypeName(XysField field) => Type.GetTypeCode(field.Type.ValueType) switch
    { TypeCode.Boolean => "Bool", TypeCode.Single => "Float32", TypeCode.Double => "Float64", _ => field.Type.ValueType.Name };
}