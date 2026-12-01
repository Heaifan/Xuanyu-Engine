using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    public string CutLayers(IEnumerable<int> indices)
    {
        var chosen = indices.Distinct().ToArray();
        string fragment = CopyLayers(chosen);
        using var input = new StringReader(fragment);
        using var reader = System.Xml.XmlReader.Create(input,ReaderSettings());
        RemapClipboardIds(ReadRoot(reader));
        var nodes=Nodes(_state.Root).ToArray();
        var selected=chosen.SelectMany(i=>nodes[i].DescendantsAndSelf()).ToHashSet();
        var ids=selected.Select(n=>(string?)n.Attribute("id")).OfType<string>().ToHashSet();
        foreach(var node in _state.Root.Descendants().Where(n=>!selected.Contains(n)))
            foreach(var attr in node.Attributes())
                if(ids.Any(id=>attr.Value=="#"+id || attr.Value.Contains("url(#"+id+")",StringComparison.Ordinal) ||
                    (attr.Name.LocalName is "begin" or "end") && attr.Value.Contains(id+".",StringComparison.Ordinal)))
                    throw new InvalidOperationException("该图层被其他 SVG 对象或动画引用，请复制或先处理引用关系。");
        DeleteLayers(chosen); return fragment;
    }
}