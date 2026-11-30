using System.Xml;
using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public readonly record struct XyvAnimationSourceSpan(int SourceIndex, int Start, int End, int Line, int LastLine);

public sealed class XyvSourceAnimationIndex
{
    public IReadOnlyList<XyvAnimationSourceSpan> Spans { get; }
    public XyvSourceAnimationIndex(string source)
    {
        using var input = new StringReader(source);
        using var reader = XmlReader.Create(input, new XmlReaderSettings
            { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        var root = XDocument.Load(reader, LoadOptions.SetLineInfo).Root!;
        var lines = LineStarts(source);
        var spans = new List<XyvAnimationSourceSpan>();
        foreach (var node in root.Descendants().Where(XyvSvgAnimationReader.IsAnimation))
        {
            var info = (IXmlLineInfo)node;
            int name = lines[info.LineNumber - 1] + info.LinePosition - 1;
            int start = source.LastIndexOf('<', name);
            int end = TagEnd(source, start);
            int last = Array.BinarySearch(lines, end - 1);
            spans.Add(new(spans.Count, start, end, info.LineNumber, last >= 0 ? last + 1 : ~last));
        }
        Spans = spans.AsReadOnly();
    }
    public int AtOffset(int offset)
    {
        foreach (var span in Spans)
            if (offset >= span.Start && offset < span.End) return span.SourceIndex;
        return -1;
    }
    public int AtLine(int line)
    {
        var matches = Spans.Where(s => s.Line <= line && line <= s.LastLine).Take(2).ToArray();
        return matches.Length == 1 ? matches[0].SourceIndex : -1;
    }
    private static int[] LineStarts(string text)
    {
        List<int> starts = [0];
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
            else if (text[i] is not ('\r' or '\n')) continue;
            starts.Add(i + 1);
        }
        return starts.ToArray();
    }
    private static int TagEnd(string text, int start)
    {
        char quote = '\0';
        for (int i = start + 1; i < text.Length; i++)
        {
            char c = text[i];
            if (quote != '\0') { if (c == quote) quote = '\0'; continue; }
            if (c is '\'' or '"') quote = c;
            else if (c == '>') return i + 1;
        }
        throw new InvalidDataException("动画声明标签未结束。");
    }
}