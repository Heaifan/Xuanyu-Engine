using Avalonia.Controls;
using XuanYu.Editor.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void ChooseContextResource(string title, (string Id, string Label)[] entries,
        Action<string> apply, Action? create, string createLabel, string emptyMessage, string? note = null)
    {
        if (entries.Length == 0 && create is null) { Status(emptyMessage); return; }
        var labels = entries.Select(e => e.Label);
        if (create is not null) labels = labels.Append(createLabel);
        var choice = new ComboBox { ItemsSource = labels.ToArray(), SelectedIndex = 0, MinWidth = 250 };
        var body = new StackPanel { Spacing = 4, Children = { choice } };
        if (note is not null) body.Children.Add(Hint(note));
        bool creating = false;
        ShowForm(title, body, () =>
        {
            int index = choice.SelectedIndex;
            if (index < 0) throw new InvalidOperationException("请选择资源或新建。");
            creating = create is not null && index == entries.Length;
            if (!creating) apply(entries[index].Id);
        }, () => { if (creating) create!(); });
    }

    private void SelectAttachedComponent(string id)
    {
        _field = id; _v2Field = ""; Refresh(true); AutoSave();
    }

    private void AddContextProperty(string componentId, bool entityContext) => Run(() =>
    {
        RequireValidSource();
        var used = _document.Package.Components[componentId].Fields.Keys.ToHashSet();
        var entries = _document.Package.Properties.Values.Where(p => !used.Contains(p.Id))
            .Select(p => (Id: p.Id, Label: p.Name + " · " + p.Id)).ToArray();
        ChooseContextResource("添加属性引用", entries, id =>
        {
            _document.Edit(root => XysV2Edits.AddProperty(XysResourceEdits.Resource(root, "components", componentId), id));
            SelectAttachedProperty(componentId, id, entityContext);
        }, () => CreateContextProperty(componentId, entityContext), "＋ 新建属性…",
            "没有可添加的独立属性。", ComponentEditNote(componentId));
    });

    private void CreateContextProperty(string componentId, bool entityContext) => Run(() =>
    {
        RequireValidSource();
        NewResource("properties", save: node =>
        {
            _document.Edit(root => XysV2Edits.CreateAndAttachProperty(root, componentId, node));
            SelectAttachedProperty(componentId, XysResourceEdits.Id(node), entityContext);
        }, note: ComponentEditNote(componentId));
    });

    private string ComponentEditNote(string componentId) =>
        $"修改来源组件：{_document.Package.Components[componentId].Name}。所有引用该组件的模板共享此定义。";

    private void SelectAttachedProperty(string componentId, string propertyId, bool entityContext)
    {
        _field = entityContext ? componentId : propertyId;
        _v2Field = entityContext ? propertyId : "";
        Refresh(true); AutoSave();
    }
}