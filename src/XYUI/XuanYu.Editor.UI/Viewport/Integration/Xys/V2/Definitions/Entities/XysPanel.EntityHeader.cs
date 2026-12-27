using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.UI.Right;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private Control EntityObjectHead(XysTemplate template)
    {
        var crumb = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Md };
        foreach (string label in new[] { "XYS", "实体库", template.Name })
        {
            if (crumb.Children.Count > 0) crumb.Children.Add(LeftSvgIcon.Create("Controls/chevron-right", 12));
            crumb.Children.Add(PropertyText(label, 11, EditorTheme.TextSub));
        }
        var labels = new StackPanel { Spacing = EditorSpacing.Xs, VerticalAlignment = VerticalAlignment.Center };
        labels.Children.Add(PropertyText(template.Name, 20, EditorTheme.TextMain, true));
        var meta = new StackPanel { Spacing = EditorSpacing.Xs, VerticalAlignment = VerticalAlignment.Center };
        meta.Children.Add(PropertyText(template.Members.Count == 0 ? "基础实体" : "复合实体", 12, EditorTheme.Accent));
        meta.Children.Add(PropertyText($"{template.Components.Count} 组件 · {template.Members.Count} 成员", 11, EditorTheme.TextSub));
        foreach (var label in meta.Children.OfType<TextBlock>()) label.TextAlignment = TextAlignment.Right;
        var row = new Grid { ColumnDefinitions = new("40,*,Auto"), ColumnSpacing = EditorSpacing.Lg, Height = 48 };
        Place(row, EntityIconFrame(template, 40, 28), 0); Place(row, labels, 0, 1); Place(row, meta, 0, 2);
        var body = new StackPanel { Spacing = EditorSpacing.Lg, Children = { crumb, row } };
        return new Border { Child = body, BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,0,0,1),
            Padding = new Thickness(0,0,0,EditorSpacing.Lg), Margin = new Thickness(0,0,0,EditorSpacing.Lg) };
    }
    private Control EntityIconFrame(XysTemplate template, int frame, int size) => new Border
    {
        Width = frame, Height = frame, CornerRadius = EditorControlStyles.Radius,
        Background = EditorTheme.AccentSoft, Child = EntityGlyph(template, size)
    };
    private Control EntityInspectorHead(string name, string detail, XysTemplate template) =>
        new RightObjectHeader(name, detail, EntityGlyph(template, 16));
}