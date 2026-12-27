using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel
{
    private Control EmptyObjects(string search)
    {
        if (search.Length > 0) return Caption("没有匹配的对象或属性。");
        if (_experimentCopy) return Caption("实验对象副本为空；请撤销或修复 JSON。");
        var body = new StackPanel { MaxWidth = 520, Margin = new Thickness(EditorSpacing.Xl, EditorSpacing.Huge), Spacing = EditorSpacing.Lg,
            HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Center };
        body.Children.Add(new ToolBrandIcon(3) { Width = 58, Height = 66, HorizontalAlignment = HorizontalAlignment.Center });
        body.Children.Add(WelcomeText("建立可复用的实验对象", 22, true));
        body.Children.Add(WelcomeText("定义实验所需的数据、属性、数值及单位。", 12));
        var cards = new Grid { ColumnDefinitions = new("*,*"), ColumnSpacing = EditorSpacing.Lg, Margin = new Thickness(0,EditorSpacing.Xl,0,EditorSpacing.Xxl) };
        Cell(cards, WelcomeCard("新建对象", "从空白对象开始定义属性", "创建对象", EditorIconPaths.Add, "Types/xyl-object", () => Run(AddObject), true), 0);
        Cell(cards, WelcomeCard("录入 JSON", "通过源码快速创建多个对象", "编辑源码", EditorIconPaths.Next, "Types/code",
            () => { SetViewMode(1); _json.Focus(); PersistWorkspace(); }, false), 1);
        body.Children.Add(cards);
        body.Children.Add(new Border { Height = 1, Background = XylExperimentPalette.GridLine });
        body.Children.Add(WelcomeText("实验工作流程", 12));
        var flow = new Grid { ColumnDefinitions = new("*,18,*,18,*"), Margin = new Thickness(EditorSpacing.Md, EditorSpacing.Xs) };
        string[] names = ["对象", "模型", "实验"], icons = ["Types/xyl-object", "Types/code", "Types/data"];
        var colors = new[] { XylExperimentPalette.Object, XylExperimentPalette.Model, XylExperimentPalette.Experiment };
        for (int i = 0; i < names.Length; i++)
        {
            var label = WelcomeText(names[i], 12, true); label.Foreground = colors[i].Accent;
            var step = new StackPanel { Spacing = EditorSpacing.Md, Children = { LeftSvgIcon.Create(icons[i], 20), label } };
            Cell(flow, new Border { Child = step, Padding = new Thickness(EditorSpacing.Sm,EditorSpacing.Lg), Background = colors[i].Header,
                BorderBrush = colors[i].Border, BorderThickness = new Thickness(1), CornerRadius = EditorControlStyles.Radius }, i*2);
            if (i < 2) Cell(flow, EditorIconGlyphs.Create(EditorIconPaths.Next, 16, EditorTheme.TextSub), i*2+1);
        }
        body.Children.Add(flow);
        body.Children.Add(WelcomeText("定义对象数据，建立数学模型，开展实验并记录结果。", 11));
        var note = WelcomeText("也可从左侧资源树双击加载已有对象。", 11);
        note.Margin = new Thickness(0,EditorSpacing.Xxl,0,0); body.Children.Add(note);
        return new ScrollViewer { Content = new Border { Background = EditorTheme.WindowBg, Child = body },
            HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
    }
    private static TextBlock WelcomeText(string text, double size, bool heading = false) => new()
    {
        Text = text, FontSize = size, FontWeight = heading ? FontWeight.SemiBold : FontWeight.Normal,
        Foreground = heading ? XylExperimentPalette.Object.Accent : EditorTheme.TextSub,
        TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center
    };
    private static Control WelcomeCard(string title, string description, string actionText, string actionIcon, string icon, Action action, bool primary)
    {
        var head = new Grid { ColumnDefinitions = new("34,*"), ColumnSpacing = EditorSpacing.Md };
        Cell(head, new Border { Width = 34, Height = 34, Background = XylExperimentPalette.Object.Header,
            CornerRadius = EditorControlStyles.Radius, Child = LeftSvgIcon.Create(icon, 20) }, 0);
        var name = WelcomeText(title,14,true); name.TextAlignment = TextAlignment.Left; name.VerticalAlignment = VerticalAlignment.Center;
        Cell(head,name,1);
        var detail = WelcomeText(description,11); detail.TextAlignment = TextAlignment.Left;
        var link = WelcomeText(actionText,12); link.TextAlignment = TextAlignment.Left; link.Foreground = XylExperimentPalette.Object.Accent;
        var button = new Button { Content = new StackPanel { Spacing = EditorSpacing.Md, Children = { head, detail, new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs, Children = { EditorIconGlyphs.Create(actionIcon, 14, XylExperimentPalette.Object.Accent), link } } } },
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        TopToolRow.StyleButton(button); button.Height = double.NaN; button.MinHeight = 110; button.MinWidth = 0;
        button.Padding = new Thickness(EditorSpacing.Lg); button.Background = primary ? XylExperimentPalette.Object.Header : EditorTheme.PanelBg;
        button.BorderBrush = primary ? XylExperimentPalette.Object.Accent : XylExperimentPalette.Object.Border;
        button.Click += (_, _) => action(); return button;
    }
    private ContextMenu ObjectMenu(Guid id, Guid? property)
    {
        var menu = new ContextMenu();
        void Add(string name, Action action)
        {
            var item = new MenuItem { Header = name };
            item.Click += (_, _) => { Select(id, property); Run(action); }; menu.Items.Add(item);
        }
        if (!Bound(id)) Add("添加属性", AddProperty);
        if (_experimentCopy)
        {
            Add("应用并返回", ApplyExperimentCopy);
            if (property is not null) Add("删除属性", RemoveSelected);
        }
        else
        {
            Add("保存对象", SaveSelected); Add("另存为", SaveSelectedAs);
            if (property is null || !Bound(id)) Add(property is null ? "移出工作台" : "删除属性", RemoveSelected);
        }
        return menu;
    }
}