using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI.Right;

internal sealed class RightInspectorTabs : DockPanel
{
    private readonly Button _basic = new() { Content = "基本属性" };
    private readonly Button _entity = new() { Content = "实体属性" };
    private readonly ContentControl _header = new()
    { HorizontalContentAlignment = HorizontalAlignment.Stretch };
    private readonly ScrollViewer _basicScroll;
    private readonly StackPanel _entityBody = EditorInspectorStyles.CreateBody();
    private readonly ScrollViewer _entityScroll;

    public RightInspectorTabs(ScrollViewer basicScroll)
    {
        _basicScroll = basicScroll;
        _entityScroll = EditorInspectorStyles.Scroll(_entityBody);
        LastChildFill = true;
        var bar = new Grid { ColumnDefinitions = new("*,*"), ColumnSpacing = EditorSpacing.Xs,
            Margin = new Thickness(EditorSpacing.Xs, EditorSpacing.Xs, EditorSpacing.Xs, EditorSpacing.Micro) };
        foreach (var button in new[] { _basic, _entity })
        {
            EditorControlStyles.ApplyButton(button);
            button.HorizontalAlignment = HorizontalAlignment.Stretch;
            bar.Children.Add(button);
        }
        Grid.SetColumn(_entity, 1);
        _basic.Click += (_, _) => SelectBasic();
        _entity.Click += (_, _) => Select(false);
        SetDock(bar, Dock.Top);
        SetDock(_header, Dock.Top);
        Children.Add(bar);
        Children.Add(_header);
        Children.Add(new Grid { Children = { _basicScroll, _entityScroll } });
        SelectBasic();
    }

    public void SetContent(Control? header, Control entityContent)
    {
        _header.Content = header;
        _header.IsVisible = header is not null;
        _entityBody.Children.Clear();
        _entityBody.Children.Add(entityContent);
    }

    public void SelectBasic() => Select(true);

    private void Select(bool basic)
    {
        _basicScroll.IsVisible = basic;
        _entityScroll.IsVisible = !basic;
        TopToolRow.Paint(_basic, basic);
        TopToolRow.Paint(_entity, !basic);
        _basic.FontWeight = basic ? FontWeight.SemiBold : FontWeight.Normal;
        _entity.FontWeight = basic ? FontWeight.Normal : FontWeight.SemiBold;
    }
}