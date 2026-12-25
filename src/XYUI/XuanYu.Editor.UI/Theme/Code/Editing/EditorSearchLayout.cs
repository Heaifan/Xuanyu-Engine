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
            var expander = Toggle(owner, "›", "展开替换", SearchPanel.IsReplaceModeProperty);
            expander.Bind(Visual.IsVisibleProperty, new Binding("TextEditor.IsReadOnly") { Source = owner, Converter = Avalonia.Data.Converters.BoolConverters.Not });
            var options = new StackPanel { Spacing = 2, MinWidth = 164 };
            options.Children.Add(Option(owner, "Aa   区分大小写", SearchPanel.MatchCaseProperty));
            options.Children.Add(Option(owner, "ab   全字匹配", SearchPanel.WholeWordsProperty));
            options.Children.Add(Option(owner, ".*   正则表达式", SearchPanel.UseRegexProperty));
            var more = Button("⋯", "高级搜索选项", () => { });
            more.Flyout = new Flyout { Content = options };
            var commands = new WrapPanel { Children = {
                Button("↑", "上一处", owner.FindPrevious), Button("↓", "下一处", () => owner.FindNext()),
                more, Button("×", "关闭查找", owner.Close) } };
            var input = new Grid { ColumnDefinitions = new("Auto,*,Auto") };
            input.Children.Add(expander); Grid.SetColumn(search, 1); input.Children.Add(search);
            Grid.SetColumn(commands, 2); input.Children.Add(commands);
            var replacements = new WrapPanel();
            replacements.Children.Add(Button("替", "替换当前匹配", () => { if (!owner.TextEditor.IsReadOnly) owner.ReplaceNext(); }));
            replacements.Children.Add(Button("全", "替换全部匹配", () => { if (!owner.TextEditor.IsReadOnly) owner.ReplaceAll(); }));
            var replaceRow = new Grid { ColumnDefinitions = new("*,Auto") };
            replaceRow.Children.Add(replace); Grid.SetColumn(replacements, 1); replaceRow.Children.Add(replacements);
            replaceRow.Bind(Visual.IsVisibleProperty, new MultiBinding {
                Converter = Avalonia.Data.Converters.BoolConverters.And,
                Bindings = { new Binding(nameof(SearchPanel.IsReplaceMode)) { Source = owner },
                    new Binding("TextEditor.IsReadOnly") { Source = owner, Converter = Avalonia.Data.Converters.BoolConverters.Not } } });
            var message = new TextBlock { Name = "PART_MessageContent", TextWrapping = Avalonia.Media.TextWrapping.Wrap, FontSize = 11 };
            scope.Register(message.Name, message);
            var messageView = new StackPanel { Name = "PART_MessageView", IsVisible = false, Children = { message } };
            scope.Register(messageView.Name, messageView);
            var body = new StackPanel { Spacing = 2, Children = { input, replaceRow, messageView } };
            input.SizeChanged += (_, e) =>
            {
                bool narrow = e.NewSize.Width < 200;
                input.ColumnDefinitions = new(narrow ? "Auto,*" : "Auto,*,Auto");
                input.RowDefinitions = new(narrow ? "Auto,Auto" : "Auto");
                Grid.SetRow(commands, narrow ? 1 : 0);
                Grid.SetColumn(commands, narrow ? 0 : 2);
                Grid.SetColumnSpan(commands, narrow ? 2 : 1);
            };
            var border = new Border { Name = "PART_Border", Background = EditorTheme.PanelHeaderBg,
                BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,0,0,1), Padding = new Thickness(2),
                VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Stretch,
                Child = body };
            scope.Register(border.Name, border);
            return border;
        });
    }

    private static TextBox Field(SearchPanel owner, INameScope scope, string name, string hint, AvaloniaProperty property)
    {
        var field = new TextBox { Name = name, PlaceholderText = hint, MinWidth = 0, MinHeight = 26, Padding = new Thickness(4, 2) };
        field.Bind(TextBox.TextProperty, new Binding(property.Name) { Source = owner, Mode = BindingMode.TwoWay });
        scope.Register(name, field);
        return field;
    }

    private static Button Button(string label, string tip, Action action)
    {
        var button = new Button { Content = label };
        TopToolRow.StyleButton(button);
        button.MinWidth = 20; button.Width = 22; button.Height = 26; button.Padding = new Thickness(2, 0);
        ToolTip.SetTip(button, tip);
        button.Click += (_, _) => action();
        return button;
    }

    private static CheckBox Option(SearchPanel owner, string label, AvaloniaProperty property)
    {
        var item = new CheckBox { Content = label, FontFamily = EditorFontStyles.Ui,
            FontSize = EditorFontStyles.Secondary, MinHeight = 28, Padding = new Thickness(6, 2) };
        item.Bind(ToggleButton.IsCheckedProperty, new Binding(property.Name) { Source = owner, Mode = BindingMode.TwoWay });
        return item;
    }

    private static ToggleButton Toggle(SearchPanel owner, string label, string tip, AvaloniaProperty property)
    {
        var button = new ToggleButton { Content = label, MinWidth = 24, Padding = new Thickness(4, 0) };
        button.Bind(ToggleButton.IsCheckedProperty, new Binding(property.Name) { Source = owner, Mode = BindingMode.TwoWay });
        ToolTip.SetTip(button, tip);
        return button;
    }
}
