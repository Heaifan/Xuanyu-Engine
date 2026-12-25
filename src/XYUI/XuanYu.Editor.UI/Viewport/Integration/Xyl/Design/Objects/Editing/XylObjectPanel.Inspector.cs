using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel
{
    private Action? _commitDescription;
    private Func<bool>? _descriptionPending;
    private TextBlock _itemName = null!, _parentName = null!, _itemType = null!,
        _itemId = null!, _itemValue = null!, _itemUnit = null!, _itemCount = null!;

    private void Inspect()
    {
        _commitDescription = null; _descriptionPending = null; _inspector.Children.Clear();
        if (_selected is not { } id)
        { _inspector.Children.Add(EditorInspectorStyles.Empty("请选择对象或属性")); return; }
        Guid? property = _property;
        _itemName = Detail(); _parentName = Detail(); _itemType = Detail(); _itemId = Detail();
        _itemValue = Detail(); _itemUnit = Detail(); _itemCount = Detail();
        _itemName.FontSize = EditorFontStyles.Body; _itemName.FontWeight = FontWeight.SemiBold;
        _inspector.Children.Add(new Border { Padding = new Thickness(8, 5), Background = EditorTheme.PanelBg,
            Child = new StackPanel { Spacing = 3, Children = { _itemName, _itemType } } });
        _inspector.Children.Add(Group("对象信息", property is null ? Row("属性数量", _itemCount) : Row("所属对象", _parentName)));
        if (property is not null && Bound(id))
            _inspector.Children.Add(Group("属性值", Row("数值", _itemValue), Row("单位", _itemUnit)));
        string text = property is { } key ? _objects.GetProperty(id, key).Description : _objects.Get(id).Description;
        if (Bound(id))
        {
            var source = _objects.Get(id).XysTemplateId!.Value;
            var asset = _context!.Resources!.ResolveAsset(source);
            var locate = new Button { Content = "定位 XYS 来源", IsEnabled = asset is not null };
            TopToolRow.StyleButton(locate);
            locate.Click += (_, _) => Run(() => _assetCommands?.LocateToolResource(asset!.SourcePath));
            _inspector.Children.Add(Group("XYS 来源", DetailText(source.ToString("D")),
                DetailText(asset?.SourcePath ?? "来源资产缺失"), DetailText(text), locate));
            _inspector.Children.Add(Group("资源身份", _itemId)); UpdateDetails(); return;
        }
        _inspector.Children.Add(EditableFields(id, property));
        var description = new TextBox { Text = text, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 64 };
        void CommitDescription()
        {
            RequireObjectClean(); string value = description.Text ?? "";
            string current = property is Guid propId ? _objects.GetProperty(id, propId).Description : _objects.Get(id).Description;
            if (value == current) return;
            if (property is { } prop) _objects.EditProperty(id, prop, p => p with { Description = value });
            else _objects.Describe(id, value);
            ObjectChanged(id); LocateObjectField(id, property, "description"); _status("描述已更新。");
        }
        _commitDescription = CommitDescription;
        _descriptionPending = () => (description.Text ?? "") != (property is Guid p
            ? _objects.GetProperty(id, p).Description : _objects.Get(id).Description);
        description.LostFocus += (_, _) => { if (_descriptionPending?.Invoke() == true) Run(CommitDescription); };
        description.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter || e.KeyModifiers != KeyModifiers.Control) return;
            e.Handled = true; Run(CommitDescription);
        };
        _inspector.Children.Add(Group("描述 / 来源", description));
        _inspector.Children.Add(Group("资源身份", _itemId));
        UpdateDetails();
    }
    private void UpdateDetails()
    {
        if (_selected is not { } id) return;
        var obj = _objects.Get(id);
        _parentName.Text = obj.Name; _itemCount.Text = obj.Properties.Count.ToString();
        if (_property is not { } key)
        { _itemName.Text = obj.Name; _itemType.Text = "Object · 对象"; _itemId.Text = obj.Id.ToString(); return; }
        var p = _objects.GetProperty(id, key);
        _itemName.Text = p.Name; _itemType.Text = "Property · " + DisplayPropertyType(id, key, p.Value.IsBoolean);
        _itemId.Text = p.Id.ToString(); _itemValue.Text = XylEditRow.FormatValue(p.Value);
        _itemUnit.Text = string.IsNullOrEmpty(p.Unit) ? "—" : p.Unit;
    }
    private static TextBlock Detail() => new() { FontFamily = EditorFontStyles.Ui, FontSize = EditorFontStyles.Body,
        Foreground = EditorTheme.TextMain, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    private static Control Row(string label, Control value)
    {
        var grid = EditorInspectorRows.Create(label);
        Cell(grid, value, 1); return grid;
    }
    private readonly Dictionary<string, bool> _inspectorExpanded = [];

    private Control Group(string title, params Control[] fields)
    {
        var body = new StackPanel { Spacing = EditorSpacing.InspectorRowGap, Margin = new Thickness(EditorSpacing.InspectorPadding, EditorSpacing.Xs) };
        foreach (var field in fields) body.Children.Add(field);
        var group = new XuanYu.Editor.UI.Right.RightPropertyGroup(title);
        group.AddControl(body);
        group.SetExpanded(_inspectorExpanded.TryGetValue(title, out bool expanded) ? expanded : title != "资源身份");
        group.ExpandedChanged += value => _inspectorExpanded[title] = value;
        return group;
    }
}