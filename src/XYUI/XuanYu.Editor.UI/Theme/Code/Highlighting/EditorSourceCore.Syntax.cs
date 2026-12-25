using Avalonia.Styling;
using AvaloniaEdit.Highlighting;
using AvaloniaEdit.Highlighting.Xshd;
using System.Xml;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorSourceCore
{
    private void ApplySyntax(bool xml)
    {
        bool dark = ActualThemeVariant == ThemeVariant.Dark;
        string strings = dark ? "#8DD9A6" : "#17683F";
        string names = dark ? "#8FC7FF" : "#285EAA";
        string numbers = dark ? "#F5C47A" : "#855017";
        string literals = dark ? "#D4AAEF" : "#704097";
        string comments = dark ? "#A6B0BD" : "#657180";
        string rules = xml ? XmlRules : JsonRules;
        string definition = $$"""
            <SyntaxDefinition name="{{(xml ? "SVG/XML" : "JSON")}}" xmlns="http://icsharpcode.net/sharpdevelop/syntaxdefinition/2008">
              <Color name="String" foreground="{{strings}}"/>
              <Color name="Name" foreground="{{names}}"/>
              <Color name="Number" foreground="{{numbers}}"/>
              <Color name="Literal" foreground="{{literals}}"/>
              <Color name="Comment" foreground="{{comments}}"/>
              {{rules}}
            </SyntaxDefinition>
            """;
        using var reader = XmlReader.Create(new StringReader(definition));
        SyntaxHighlighting = HighlightingLoader.Load(reader, HighlightingManager.Instance);
    }

    private const string JsonRules = """
          <RuleSet>
            <Rule color="Name">"(?:\\.|[^"\\])*"(?=\s*:)</Rule>
            <Rule color="String">"(?:\\.|[^"\\])*"</Rule>
            <Rule color="Number">-?\b\d+(?:\.\d+)?(?:[eE][+-]?\d+)?\b</Rule>
            <Keywords color="Literal"><Word>true</Word><Word>false</Word><Word>null</Word></Keywords>
          </RuleSet>
        """;

    private const string XmlRules = """
          <RuleSet>
            <Span color="Comment" multiline="true"><Begin>&lt;!--</Begin><End>--&gt;</End></Span>
            <Span color="String" multiline="true"><Begin>&lt;!\[CDATA\[</Begin><End>\]\]&gt;</End></Span>
            <Span color="Literal" multiline="true"><Begin>&lt;\?</Begin><End>\?&gt;</End></Span>
            <Span color="Name" multiline="true">
              <Begin>&lt;</Begin><End>&gt;</End>
              <RuleSet>
                <Span color="String" multiline="true"><Begin>"</Begin><End>"|(?=&lt;)</End></Span>
                <Span color="String" multiline="true"><Begin>'</Begin><End>'|(?=&lt;)</End></Span>
                <Rule color="Literal">[\w:.-]+(?=\s*=)</Rule>
              </RuleSet>
            </Span>
            <Rule color="Literal">&amp;[\w#]+;</Rule>
          </RuleSet>
        """;
}
