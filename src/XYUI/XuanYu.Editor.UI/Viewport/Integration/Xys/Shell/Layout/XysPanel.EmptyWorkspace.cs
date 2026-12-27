using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private Control BuildEmptyWorkspace()
    {
        var body = new StackPanel { MaxWidth = 520, Margin = new Thickness(EditorSpacing.Xxxl,EditorSpacing.Huge), Spacing = EditorSpacing.Lg,
            HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Center };
        body.Children.Add(new ToolBrandIcon(2) { Width = 58, Height = 66, HorizontalAlignment = HorizontalAlignment.Center });
        var (title, subtitle, note) = _mode switch
        {
            0 => ("定义数据的基本语言", "自由定义值类型、属性及其约束。", "由值类型定义属性，再通过组件组织属性。"),
            1 => ("将属性组织成可复用的组件", "把相关属性组合为可复用的数据结构。", "组件定义数据结构，不预设任何游戏业务。"),
            _ => ("构建你的实体与组成结构", "从单个对象到多级装配，定义可复用的实体模板。", "模板用于定义内容，场景实例由世界工作区管理。")
        };
        body.Children.Add(EmptyText(title, 22, true));
        body.Children.Add(EmptyText(subtitle, 12));
        var cards = new Grid { ColumnDefinitions = new(_mode == 1 ? "*" : "*,12,*"), Margin = new Thickness(0,EditorSpacing.Xl,0,EditorSpacing.Xxl) };
        if (_mode == 0)
        {
            Place(cards, EmptyCard("自定义值类型", "定义数值、文本或枚举等类型", "M2 14 L8 2 14 14 M4 10 H12", () => NewResource("types"), true), 0);
            Place(cards, EmptyCard("新建属性", "定义名称、类型、默认值及单位", "M3 2 H13 V14 H3 Z M5 5 H11 M5 9 H11", () => NewResource("properties")), 0, 2);
        }
        else if (_mode == 1)
            Place(cards, EmptyCard("新建组件", "添加属性引用，设置组件默认值", "M2 2 H14 V14 H2 Z M8 2 V14 M2 8 H14", () => NewResource("components"), true), 0);
        else
        {
            Place(cards, EmptyCard("新建基础模板", "绑定组件，定义一个基础实体", "M8 1 L14 5 V11 L8 15 2 11 V5 Z M2 5 L8 9 14 5 M8 9 V15", () => NewResource("templates"), true), 0);
            Place(cards, EmptyCard("新建复合模板", "组合已有模板，形成父子结构", "M6 1 H10 V5 H6 Z M1 11 H5 V15 H1 Z M11 11 H15 V15 H11 Z M8 5 V8 H3 V11 M8 8 H13 V11", () => NewResource("templates", true)), 0, 2);
        }
        body.Children.Add(cards);
        body.Children.Add(new Border { Height = 1, Background = EditorTheme.Border });
        body.Children.Add(EmptyText("结构关系", 12));
        body.Children.Add(EmptyRelation(_mode == 0 ? ["值类型", "属性", "组件"] : _mode == 1 ? ["属性", "组件", "实体模板"] : ["基础模板", "复合模板", "场景实例"]));
        body.Children.Add(EmptyText(note, 11));
        var footer = EmptyText("选中资源后，在此编辑结构并显示属性检查器。", 11);
        footer.Margin = new Thickness(0,EditorSpacing.Huge,0,0); body.Children.Add(footer);
        return new ScrollViewer { Content = new Border { Child = body, Background = EditorTheme.WindowBg },
            HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
    }
    private static TextBlock EmptyText(string text, double size, bool heading = false) => new()
    {
        Text = text, FontSize = size, FontWeight = heading ? FontWeight.SemiBold : FontWeight.Normal,
        Foreground = heading ? EditorTheme.TextMain : EditorTheme.TextSub,
        TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center
    };
}