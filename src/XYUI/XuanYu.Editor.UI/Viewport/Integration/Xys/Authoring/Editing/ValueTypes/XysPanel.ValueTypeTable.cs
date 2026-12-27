using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using System.Text.Json.Nodes;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void ShowValueType(JsonObject type)
    {
        bool isEnum = Entries(type) == "members";
        var entries = type[Entries(type)]!.AsArray().OfType<JsonObject>().ToArray();
        if (!entries.Any(n => XysResourceEdits.Id(n) == _field)) _field = "";
        _rows.Children.Add(ValueTypeHead(type, isEnum, entries.Length));
        var body = new StackPanel { Children = { ValueTypeTools(isEnum) } };
        body.Children.Add(new Border { Height = 28, Background = EditorTheme.PanelHeaderBg,
            BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,1,0,1),
            Child = ComponentColumns(isEnum ? ["成员名称", "成员 ID", "枚举值"] : ["字段名称", "数据类型", "默认值"], false, true) });
        foreach (var entry in entries) body.Children.Add(ValueTypeRow(entry, isEnum));
        var note = Hint(entries.Length == 0 ? (isEnum ? "尚无成员，请添加枚举成员。" : "尚无字段，请添加结构体字段。") :
            "选择表格中的项目，在右侧编辑；支持复制、排序和删除。");
        note.Margin = new Thickness(12,8,12,10); note.FontSize = 11; body.Children.Add(note);
        var card = PropertyCard(isEnum ? "枚举定义" : "结构体定义", "type.definition", body);
        card.Margin = new Thickness(0,EditorSpacing.Xl,0,EditorSpacing.Xl); _rows.Children.Add(card);
        _rows.Children.Add(LabeledCommand("重命名类型", "M2 11 L10 3 13 6 5 14 H2 Z M8 5 L11 8", () => ResourceName("types", _resource)));
        _rows.Children.Add(PropertyNote(isEnum ? "枚举值必须唯一；成员 ID 用于引用。" : "结构体字段可引用基础类型或其他合法的自定义类型。"));
    }
    private Control ValueTypeHead(JsonObject type, bool isEnum, int count)
    {
        var crumb = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Md };
        foreach (string label in new[] { "XYS", "值类型", ResourceName(type) })
        {
            if (crumb.Children.Count > 0) crumb.Children.Add(LeftSvgIcon.Create("Controls/chevron-right", 12));
            crumb.Children.Add(PropertyText(label, 11, EditorTheme.TextSub));
        }
        var glyph = ToolGlyph(isEnum ? "M2 3 H4 M7 3 H14 M2 8 H4 M7 8 H14 M2 13 H4 M7 13 H14" : "M6 2 H4 V6 L2 8 4 10 V14 H6 M10 2 H12 V6 L14 8 12 10 V14 H10");
        glyph.Stroke = EditorTheme.Accent; glyph.Width = glyph.Height = 20;
        var icon = new Border { Width = 40, Height = 40, CornerRadius = EditorControlStyles.Radius, Background = EditorTheme.AccentSoft, Child = glyph };
        var name = new StackPanel { Spacing = EditorSpacing.Xs, VerticalAlignment = VerticalAlignment.Center, Children = {
            PropertyText(ResourceName(type), 20, EditorTheme.TextMain, true) } };
        var meta = new StackPanel { Spacing = EditorSpacing.Xs, VerticalAlignment = VerticalAlignment.Center, Children = {
            PropertyText(isEnum ? "枚举（Enum）" : "结构体（Struct）", 12, EditorTheme.Accent),
            PropertyText($"{count} 个{(isEnum ? "成员" : "字段")}", 11, EditorTheme.TextSub) } };
        foreach (var child in meta.Children.OfType<TextBlock>()) child.TextAlignment = TextAlignment.Right;
        var line = new Grid { ColumnDefinitions = new("40,*,Auto"), ColumnSpacing = EditorSpacing.Lg, Height = 48 };
        Place(line, icon, 0); Place(line, name, 0, 1); Place(line, meta, 0, 2);
        return new Border { BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,0,0,1), Padding = new Thickness(0,0,0,EditorSpacing.Lg),
            Child = new StackPanel { Spacing = EditorSpacing.Lg, Children = { crumb, line } } };
    }
    private Control ValueTypeTools(bool isEnum)
    {
        var bar = new WrapPanel { Margin = new Thickness(EditorSpacing.Lg) };
        var add = LabeledCommand(isEnum ? "添加成员" : "添加字段", "M8 2 V14 M2 8 H14", AddEntry);
        add.Margin = new Thickness(0,0,EditorSpacing.Sm,0); bar.Children.Add(add);
        foreach (var (tip, path, action) in new (string, string, Action)[] {
            ("编辑", "M2 11 L10 3 13 6 5 14 H2 Z M8 5 L11 8", EditEntry),
            ("上移", "M8 14 V2 M3 7 L8 2 13 7", () => MoveEntry(-1)),
            ("下移", "M8 2 V14 M3 9 L8 14 13 9", () => MoveEntry(1)),
            ("删除", "M3 7 H13 V9 H3 Z", DeleteEntry) })
        {
            var button = IconCommand(tip, path, action); button.Margin = new Thickness(0,0,EditorSpacing.Xs,0); bar.Children.Add(button);
        }
        return bar;
    }
    private Control ValueTypeRow(JsonObject entry, bool isEnum)
    {
        string id = XysResourceEdits.Id(entry); bool selected = _field == id;
        void Select() { _field = id; Refresh(false); NavigateSource(); }
        var button = Command("", Select, id);
        button.Height = 28; button.Margin = new Thickness(EditorSpacing.Sm,EditorSpacing.Micro); button.Padding = new Thickness(EditorSpacing.Micro,0);
        button.HorizontalAlignment = HorizontalAlignment.Stretch; button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        button.Content = ComponentColumns(isEnum ? [ResourceName(entry), id, DisplayJson(entry["value"])] :
            [ResourceName(entry), DisplayJson(entry["type"]), DisplayJson(entry["default"])], selected, false);
        button.Background = selected ? EditorTheme.AccentSoft : Brushes.Transparent;
        button.BorderBrush = selected ? EditorTheme.Accent : Brushes.Transparent;
        button.Resources["ButtonBackgroundPointerOver"] = selected ? EditorTheme.AccentSoft : EditorTheme.Hover;
        button.Resources["ButtonBorderBrushPointerOver"] = button.BorderBrush;
        button.Resources["ButtonBackgroundPressed"] = selected ? EditorTheme.AccentSoft : EditorTheme.Pressed;
        button.Resources["ButtonBorderBrushPressed"] = button.BorderBrush;
        button.ContextMenu = new ContextMenu { ItemsSource = new[] {
            Menu("编辑 / 重命名", () => { Select(); EditEntry(); }), Menu("复制", () => { Select(); CopyEntry(); }),
            Menu("上移", () => { Select(); MoveEntry(-1); }), Menu("下移", () => { Select(); MoveEntry(1); }),
            Menu("删除", () => { Select(); DeleteEntry(); }) } };
        return new Border { Child = button, BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,0,0,1) };
    }
}