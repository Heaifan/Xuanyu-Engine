using System.Xml;
using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    internal static XElement ReadAssetRoot(string path)
    {
        using var reader = XmlReader.Create(path,ReaderSettings());
        return ReadRoot(reader);
    }

    private static XElement CachedGeometry(XElement root,XElement node)
    {
        string href = (string?)node.Attribute("href") ?? "";
        if (!href.StartsWith('#')) throw new InvalidDataException("资产引用缺少本地几何定义。");
        return root.Descendants(Ns+"g").SingleOrDefault(g=>(string?)g.Attribute("id")==href[1..])
            ?? throw new InvalidDataException("资产引用缺少本地几何定义。");
    }

    private static void ResolveReferences(XElement root, ReferenceLoad load)
    {
        var shared = new Dictionary<Guid,string>();
        var keys = new HashSet<string>();
        var previous = new HashSet<string>();
        foreach (var node in EditableNodes(root).Where(n=>ReadReference(n) is not null).ToArray())
        {
            var id = ReadReference(node)!.Value;
            string href = (string?)node.Attribute("href") ?? "";
            if (!href.StartsWith('#') || href.Length == 1) throw new InvalidDataException("无效资产引用键。");
            string key = href[1..]; previous.Add(key);
            var source = load.Read(id).Root;
            bool independent = HasReferenceOverrides(node) || source.Descendants().Any(XyvSvgAnimationReader.IsAnimation);
            if (!independent && shared.TryGetValue(id,out string? existing))
                key = existing;
            else
            {
                if (!keys.Add(key))
                {
                    key = "xya_" + ((string?)node.Attribute(IdentityAttribute) ?? Guid.NewGuid().ToString("N"));
                    keys.Add(key);
                }
                if (!independent) shared.Add(id,key);
                var variant=new XElement(source);
                ApplyReferenceOffsets(variant,node); ApplyReferencePaint(variant,node); ApplyReferenceClock(variant,node);
                SetReferenceDefinition(root,ReferenceGeometry(variant,key));
            }
            node.SetAttributeValue("href","#"+key);
        }
        var live = root.Descendants().Attributes("href").Select(a=>a.Value).ToHashSet();
        foreach (var definition in root.Elements(Ns+"defs").Elements(Ns+"g").ToArray())
            if ((string?)definition.Attribute("id") is { } id && previous.Contains(id) && !live.Contains("#"+id))
                definition.Remove();
    }

    private static void SetReferenceDefinition(XElement root,XElement geometry)
    {
        string key = (string)geometry.Attribute("id")!;
        var cached = root.Elements(Ns+"defs").Elements(Ns+"g").SingleOrDefault(g=>(string?)g.Attribute("id")==key);
        if (cached is not null) { cached.ReplaceWith(geometry); return; }
        var defs = root.Element(Ns+"defs");
        if (defs is null) { defs = new XElement(Ns+"defs"); root.AddFirst(defs); }
        defs.Add(geometry);
    }

    private static XElement ReferenceGeometry(XElement source,string key)
    {
        // 嵌套符号在快照中只保留普通 SVG 引用；真实依赖仍属于其源资产。
        foreach (var a in source.DescendantsAndSelf().Attributes().Where(a=>a.Name.LocalName is ReferenceAttribute or ReferenceOffsetsAttribute or SourcePathAttribute or StrokeSpaceAttribute or ClockAttribute).ToArray()) a.Remove();
        foreach(var path in EditableNodes(source).Where(n=>n.Name==Ns+"path"))
            if(SourcePathKey(path) is { } id) path.SetAttributeValue(SourcePathAttribute,id);
        var content = new XElement(Ns+"g",source.Attributes().Where(a=>!a.IsNamespaceDeclaration &&
            a.Name.LocalName is not ("viewBox" or "width" or "height" or "version" or SymbolKindAttribute)),source.Elements());
        foreach (var (name,value) in new[] { ("fill","black"),("stroke","none"),("stroke-width","1") })
            if (content.Attribute(name) is null) content.SetAttributeValue(name,value);
        var fragment = new XElement(Ns+"svg",content);
        RemapClipboardIds(fragment,id=>key+"_"+id);
        return new XElement(Ns+"g",new XAttribute("id",key),fragment.Elements());
    }
}