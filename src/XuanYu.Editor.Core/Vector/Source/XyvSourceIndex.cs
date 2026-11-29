using System.Xml;
using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public static class XyvSourceIndex
{
    public static IReadOnlyDictionary<Guid, int> Lines(string source, IReadOnlyList<XyvTreeItem>? tree = null)
    {
        using var input = new StringReader(source);
        using var reader = XmlReader.Create(input, new XmlReaderSettings
            { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        var root = XDocument.Load(reader, LoadOptions.SetLineInfo).Root;
        Dictionary<Guid, int> lines = [];
        if (root is null) return lines;
        var nodes=XyvDocument.EditableNodes(root).ToArray();
        for(int i=0;i<nodes.Length;i++)
        {
            var node=nodes[i];
            Guid id=tree is not null && tree.Count==nodes.Length?tree[i].Id:
                Guid.TryParse((string?)node.Attribute("data-xyv-id"),out var parsed)?parsed:Guid.Empty;
            if(id!=Guid.Empty) lines.TryAdd(id,((IXmlLineInfo)node).LineNumber);
        }
        return lines;
    }
}