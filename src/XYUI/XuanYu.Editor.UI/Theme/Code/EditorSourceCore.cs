using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Markup.Xaml.Styling;
using AvaloniaEdit;
using AvaloniaEdit.Highlighting;
using AvaloniaEdit.Highlighting.Xshd;
using System.Xml;
using XuanYu.Editor.Source;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorSourceCore : TextEditor
{
    protected override Type StyleKeyOverride => typeof(TextEditor);
    public EditorSourceCore(bool xml = false)
    {
        Styles.Add(new StyleInclude(new Uri("avares://AvaloniaEdit/"))
        { Source = new Uri("avares://AvaloniaEdit/Themes/Fluent/AvaloniaEdit.xaml") });
        FontFamily = EditorCodeStyles.Font;
        FontSize = EditorCodeStyles.FontSize;
        Background = EditorTheme.InputBg;
        Foreground = EditorTheme.TextMain;
        ShowLineNumbers = true;
        WordWrap = true;
        SyntaxHighlighting = xml ? HighlightingManager.Instance.GetDefinition("XML") : LoadJsonHighlighting();
        _ = new EditorSourceFolding(this, xml);
        Options.HighlightCurrentLine = true;
        Options.EnableHyperlinks = false;
        Options.EnableEmailHyperlinks = false;
        Options.InheritWordWrapIndentation = true;
        Options.WordWrapIndentation = 12;
        TextArea.TextView.CurrentLineBackground = EditorTheme.AccentSoft;
        TextArea.TextView.CurrentLineBorder = null;
        AvaloniaEdit.Search.SearchPanel.Install(TextArea);
        TextArea.IndentationStrategy = new AvaloniaEdit.Indentation.DefaultIndentationStrategy();
        Options.ConvertTabsToSpaces = true;
        Options.IndentationSize = 2;
        AddHandler(InputElement.PointerWheelChangedEvent, (_, e) =>
        {
            if (e.KeyModifiers != KeyModifiers.Control || e.Delta.Y == 0) return;
            FontSize = Math.Clamp(FontSize + Math.Sign(e.Delta.Y), 10, 20);
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
    }

    private static IHighlightingDefinition LoadJsonHighlighting()
    {
        const string definition = """
            <SyntaxDefinition name="JSON" xmlns="http://icsharpcode.net/sharpdevelop/syntaxdefinition/2008">
              <Color name="String" foreground="#228052"/>
              <Color name="Property" foreground="#285EAA"/>
              <Color name="Number" foreground="#94601D"/>
              <Color name="Literal" foreground="#8052A2"/>
              <RuleSet>
                <Rule color="Property">"(?:\\.|[^"\\])*"(?=\s*:)</Rule>
                <Rule color="String">"(?:\\.|[^"\\])*"</Rule>
                <Rule color="Number">-?\b\d+(?:\.\d+)?(?:[eE][+-]?\d+)?\b</Rule>
                <Keywords color="Literal"><Word>true</Word><Word>false</Word><Word>null</Word></Keywords>
              </RuleSet>
            </SyntaxDefinition>
            """;
        using var reader = XmlReader.Create(new StringReader(definition));
        return HighlightingLoader.Load(reader, HighlightingManager.Instance);
    }

    public void Reveal(JsonSourceRange range)
    {
        CaretOffset = range.Start;
        Select(range.Start, 0);
        ScrollToLine(Document.GetLineByOffset(range.Start).LineNumber);
    }

    public Control BuildView(TextBlock feedback, TextBlock position, Action format,
        Action discard, Action<string> report)
    {
        var root = new Grid { RowDefinitions = new("32,*,Auto") };
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3,
            Background = EditorTheme.PanelHeaderBg };
        tools.Children.Add(EditorJsonSourceView.Icon("格式化 JSON", "M5 2L2 5V7L1 8L2 9V11L5 14 M11 2L14 5V7L15 8L14 9V11L11 14", format));
        tools.Children.Add(EditorJsonSourceView.Icon("复制 JSON", "M5 5H14V14H5Z M2 11V2H11", null));
        ((Button)tools.Children[1]).Click += async (_, _) =>
        {
            try { if (TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard) await clipboard.SetTextAsync(Text); }
            catch (Exception error) { report(error.Message); }
        };
        tools.Children.Add(EditorJsonSourceView.Icon("切换自动换行", "M2 3H14 M2 7H11 Q15 7 15 11 Q15 14 11 14H5 M8 11L5 14L8 16", () => WordWrap = !WordWrap));
        tools.Children.Add(EditorJsonSourceView.Icon("放弃草稿", "M3 3L13 13 M13 3L3 13", discard));
        var footer = EditorCodeStyles.Footer(feedback, position);
        Grid.SetRow(this, 1); Grid.SetRow(footer, 2);
        root.Children.Add(tools); root.Children.Add(this); root.Children.Add(footer);
        return root;
    }
}
