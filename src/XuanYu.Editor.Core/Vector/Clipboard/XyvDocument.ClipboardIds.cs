using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    private static void RemapClipboardIds(XElement fragment, Func<string,string>? rename = null, bool preserveExternal = false)
    {
        var map = fragment.Descendants().Attributes("id").ToDictionary(a=>a.Value,a=>rename?.Invoke(a.Value) ?? "copy_"+Guid.NewGuid().ToString("N"));
        string Resolve(string id) => map.TryGetValue(id,out var replacement) ? replacement : preserveExternal ? id :
            throw new InvalidOperationException($"复制内容依赖未选中的 SVG 对象：{id}。请一并选择依赖对象。");
        foreach (var node in fragment.Descendants())
        {
            node.SetAttributeValue(IdentityAttribute,null);
            // 新实例获得独立身份，不继承源资产的编辑锁。
            node.SetAttributeValue(LayerLockAttribute,null);
            if (node.Attribute("id") is { } id) id.Value = Resolve(id.Value);
            foreach (var attr in node.Attributes().Where(a=>!a.IsNamespaceDeclaration && a.Name.LocalName!="id").ToArray())
            {
                string value = attr.Value;
                if ((attr.Name.LocalName is "href" or InstanceClipAttribute) && value.StartsWith('#')) value = "#"+Resolve(value[1..]);
                value = Regex.Replace(value,@"url\(\s*#([^\s)]+)\s*\)",m=>"url(#"+Resolve(m.Groups[1].Value)+")");
                if (attr.Name.LocalName is "begin" or "end")
                    value = Regex.Replace(value,@"(^|;)\s*([A-Za-z_][\w-]*)\.(begin|end|repeat\b)",m=>m.Groups[1].Value+Resolve(m.Groups[2].Value)+"."+m.Groups[3].Value);
                attr.Value = value;
            }
        }
    }
}