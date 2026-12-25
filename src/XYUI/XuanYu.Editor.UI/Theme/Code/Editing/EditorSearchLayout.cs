using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using AvaloniaEdit.Search;

namespace XuanYu.Editor.UI;

internal static class EditorSearchLayout
{
    public static void Apply(SearchPanel panel)
    {
        panel.Margin = new Thickness(0);
        panel.HorizontalAlignment = HorizontalAlignment.Stretch;
        panel.Template = new FuncControlTemplate<SearchPanel>((owner, scope) =>
        {
            var search = Field(owner, scope, "PART_searchTextBox", "查找", SearchPanel.SearchPatternProperty);
            var replace = Field(owner, scope, "PART_replaceTextBox", "替换", SearchPanel.ReplacePatternProperty);
            var close = Button("×", "关闭查找", owner.Close);
            var input = new Grid { ColumnDefinitions = new("*,Auto") };
            input.Children.Add(search); Grid.SetColumn(close, 1); input.Children.Add(close);
            var options = new WrapPanel();
            options.Children.Add(Toggle(owner, "Aa", "区分大小写", SearchPanel.MatchCaseProperty));
            options.Children.Add(Toggle(owner, "ab", "全字匹配", SearchPanel.WholeWordsProperty));
            options.Children.Add(Toggle(owner, ".*", "正则表达式", SearchPanel.UseRegexProperty));
            options.Children.Add(Button("↑", "上一处", owner.FindPrevious));
            options.Children.Add(Button("↓", "下一处", () => owner.FindNext()));
            var expander = Toggle(owner, "›", "展开替换", SearchPanel.IsReplaceModeProperty);
            expander.Bind(Visual.IsVisibleProperty, new Binding("TextEditor.IsReadOnly") { Source = owner, Converter = Avalonia.Data.Converters.BoolConverters.Not });
            options.Children.Add(expander);
            var replacements = new WrapPanel();
            replacements.Children.Add(Button("替换", "替换当前匹配", owner.ReplaceNext));
            replacements.Children.Add(Button("全部", "替换全部匹配", owner.ReplaceAll));
            var replaceRow = new StackPanel { Children = { replace, replacements } };
            replaceRow.Bind(Visual.IsVisibleProperty, new Binding(nameof(SearchPanel.IsReplaceMode)) { Source = owner });
            var message = new TextBlock { Name = "PART_MessageContent", TextWrapping = Avalonia.Media.TextWrapping.Wrap, FontSize = 11 };
            scope.Register(message.Name, message);
            var messageView = new StackPanel { Name = "PART_MessageView", IsVisible = false, Children = { message } };
            scope.Register(messageView.Name, messageView);
            var border = new Border { Name = "PART_Border", Background = EditorTheme.PanelHeaderBg,
                BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(1), Padding = new Thickness(4),
                VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Stretch,
                Child = new StackPanel { Spacing = 3, Children = { input, options, replaceRow, messageView } } };
            scope.Register(border.Name, border);
            return border;
        });
    }

    private static TextBox Field(SearchPanel owner, INameScope scope, string name, string hint, AvaloniaProperty property)
    {
        var field = new TextBox { Name = name, PlaceholderText = hint, MinWidth = 0 };
        field.Bind(TextBox.TextProperty, new Binding(property.Name) { Source = owner, Mode = BindingMode.TwoWay });
        scope.Register(name, field);
        return field;
    }

    private static Button Button(string label, string tip, Action action)
    {
        var button = new Button { Content = label };
        TopToolRow.StyleButton(button);
        button.MinWidth = 24; button.Padding = new Thickness(4, 0);
        ToolTip.SetTip(button, tip);
        button.Click += (_, _) => action();
        return button;
    }

    private static ToggleButton Toggle(SearchPanel owner, string label, string tip, AvaloniaProperty property)
    {
        var button = new ToggleButton { Content = label, MinWidth = 24, Padding = new Thickness(4, 0) };
        button.Bind(ToggleButton.IsCheckedProperty, new Binding(property.Name) { Source = owner, Mode = BindingMode.TwoWay });
        ToolTip.SetTip(button, tip);
        return button;
    }
}
