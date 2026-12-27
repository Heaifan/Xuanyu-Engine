using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static class XyrWorkflowChoice
{
    internal static Control Arrow() => EditorSelectionGlyphs.CreateDropDownIcon();

    internal static Control Build(TextBox field, Func<IReadOnlyList<string>> choices,
        Action selected, string? create = null) => Shell(field, anchor =>
    {
        var options = choices().Select(name => new EditorChoiceOption(name, null,
            () => { field.Text = name; selected(); }, IconPath: EditorIconPaths.Variable)).ToList();
        if (create is not null)
            options.Add(new EditorChoiceOption(create, null, () => Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            { field.Focus(); field.SelectAll(); }), true));
        EditorChoicePopup.Show(anchor, options, field.Text, "当前位置暂无已定义变量");
    }, create is null ? "选择可引用变量" : "选择已有名称或新建");

    internal static Control BuildSelection(TextBox field, Func<IEnumerable<(string Label, Action Select)>> choices,
        string emptyHint = "暂无可选项") => BuildSelection(field,
            () => choices().Select(option => (option.Label, (string?)null, option.Select)), emptyHint);

    internal static Control BuildSelection(TextBox field, Func<IEnumerable<(string Label, string? Detail, Action Select)>> choices,
        string emptyHint = "暂无可选项")
    {
        field.IsReadOnly = true;
        return Shell(field, anchor => EditorChoicePopup.Show(anchor, choices().Select(option =>
            new EditorChoiceOption(option.Label, option.Detail, option.Select)).ToArray(), field.Text, emptyHint),
            "选择已有项目");
    }

    private static Control Shell(TextBox field, Action<Control> open, string tip)
    {
        var row = new Grid { ColumnDefinitions = new("*,22") };
        var button = new Button { Content = Arrow() };
        EditorToolStyles.ApplyButton(button);
        button.Focusable = true; button.Width = 22; button.MinWidth = 0; button.Height = button.MinHeight = EditorSelectionStyles.SelectorHeight;
        button.Padding = new Thickness(0); button.HorizontalAlignment = HorizontalAlignment.Stretch;
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.VerticalContentAlignment = VerticalAlignment.Center;
        field.Height = field.MinHeight = EditorSelectionStyles.SelectorHeight; field.MinWidth = 0; field.FontSize = 12;
        field.Padding = new Thickness(EditorSpacing.Xs, 0); field.VerticalContentAlignment = VerticalAlignment.Center;
        field.CornerRadius = new CornerRadius(3, 0, 0, 3);
        button.CornerRadius = new CornerRadius(0, 3, 3, 0);
        button.BorderThickness = new Thickness(0, 1, 1, 1);
        field.Background = button.Background = EditorTheme.PanelBg;
        field.BorderBrush = button.BorderBrush = EditorTheme.Border;
        ToolTip.SetTip(button, tip);
        button.Click += (_, e) => { e.Handled = true; open(row); };
        if (field.IsReadOnly)
            field.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
            {
                if (!e.GetCurrentPoint(field).Properties.IsLeftButtonPressed) return;
                e.Handled = true; open(row);
            }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        row.Children.Add(field); Grid.SetColumn(button, 1); row.Children.Add(button);
        return row;
    }

    internal static Button Summary(TextBlock caption, ContentControl arrow)
    {
        var content = new Grid { ColumnDefinitions = new("*,22") };
        caption.HorizontalAlignment = HorizontalAlignment.Stretch;
        caption.Margin = new Thickness(EditorSpacing.Xs, 0, 0, 0); caption.FontSize = 12;
        content.Children.Add(caption);
        var divider = new Border { Child = arrow, BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(1, 0, 0, 0) };
        Grid.SetColumn(divider, 1); content.Children.Add(divider);
        var button = new Button { Content = content }; EditorToolStyles.ApplyButton(button);
        button.HorizontalAlignment = HorizontalAlignment.Stretch;
        button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        button.VerticalContentAlignment = VerticalAlignment.Center;
        button.Height = button.MinHeight = EditorSelectionStyles.SelectorHeight; button.MinWidth = 0;
        button.Padding = new Thickness(0); button.CornerRadius = EditorSelectionStyles.SelectorRadius;
        button.Background = EditorTheme.PanelBg; button.BorderBrush = EditorTheme.Border;
        return button;
    }
}