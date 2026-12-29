using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Threading;
using AvaloniaEdit;
using XuanYu.Editor.Source;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorSourceCore : TextEditor
{
    protected override Type StyleKeyOverride => typeof(TextEditor);
    public EditorSourceCore(bool xml = false, bool plain = false, bool showLineNumbers = true)
    {
        Styles.Add(new StyleInclude(new Uri("avares://AvaloniaEdit/"))
        { Source = new Uri("avares://AvaloniaEdit/Themes/Fluent/AvaloniaEdit.xaml") });
        ApplySourceAppearance();
        FontFamily = EditorCodeStyles.Font;
        FontSize = EditorCodeStyles.FontSize;
        Background = EditorTheme.InputBg;
        Foreground = EditorTheme.TextMain;
        ShowLineNumbers = showLineNumbers;
        LineNumbersForeground = EditorTheme.TextMuted;
        LineNumbersMargin = new Thickness(4, 0, 4, 0);
        TextArea.SelectionBrush = EditorTheme.AccentSoft;
        TextArea.SelectionForeground = EditorTheme.TextMain;
        TextArea.SelectionBorder = new Avalonia.Media.Pen(EditorTheme.Accent);
        TextArea.SelectionCornerRadius = 2;
        SearchResultsBrush = EditorTheme.Pressed;
        WordWrap = true;
        if (!plain)
        {
            ApplySyntax(xml);
            ActualThemeVariantChanged += (_, _) => ApplySyntax(xml);
            _ = new EditorSourceFolding(this, xml);
            TextArea.TextView.BackgroundRenderers.Add(new EditorIndentGuides());
        }
        Options.HighlightCurrentLine = true;
        Options.EnableHyperlinks = false;
        Options.EnableEmailHyperlinks = false;
        Options.InheritWordWrapIndentation = true;
        Options.WordWrapIndentation = 12;
        TextArea.TextView.CurrentLineBackground = EditorTheme.AccentSoft;
        TextArea.TextView.CurrentLineBorder = null;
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

    protected override void OnApplyTemplate(Avalonia.Controls.Primitives.TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        EditorSearchLayout.Apply(SearchPanel);
    }

    public void Reveal(JsonSourceRange range) => RevealSelection(range.Start, 0);

    public void RevealSelection(int start, int length)
    {
        CaretOffset = start;
        Select(start, length);
        ScrollToLine(Document.GetLineByOffset(start).LineNumber);
    }

    public string PositionLabel(string format = "JSON") =>
        $"行 {TextArea.Caret.Line} · 列 {TextArea.Caret.Column} · {format}";

    public Button SearchButton() => EditorCodeStyles.Icon("查找 (Ctrl+F)",
        "M7 2 A5 5 0 1 0 7 12 A5 5 0 1 0 7 2 M11 11L15 15",
        () =>
        {
            SearchPanel.Open();
            Dispatcher.UIThread.Post(SearchPanel.Reactivate, DispatcherPriority.Loaded);
        });
}
