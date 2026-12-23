using System.Xml.Linq;
using XuanYu.Render;

namespace XuanYu.Editor.UI;

internal sealed class XyvNativeStyle
{
    private static readonly string[] Inherited = ("fill stroke stroke-width fill-rule clip-rule fill-opacity stroke-opacity " +
        "stroke-linecap stroke-linejoin stroke-dasharray stroke-dashoffset stroke-miterlimit font-family font-size font-weight text-anchor letter-spacing visibility").Split(' ');
    private static readonly string[] Local = ["opacity", "clip-path", "filter", "vector-effect"];
    private readonly Dictionary<string,string> _values = new(StringComparer.Ordinal);
    public XyvNativeStyle(XElement e, XyvNativeStyle? parent, string geometry)
    {
        if (parent is not null)
            foreach (string key in Inherited)
                if (parent._values.TryGetValue(key,out string? value)) _values[key]=value;
        if (e.Name.LocalName == "svg") geometry += " data-xya-symbol";
        if (e.Name.LocalName == "use") geometry += " data-xya-ref data-xya-node-offsets data-xya-stroke-space data-xya-clock data-xya-clip";
        if (e.Name.LocalName == "path") geometry += " data-xya-path-key";
        var allowed = ("id transform transform-origin style data-xyv-id data-xyv-pivot data-xyv-anchor-modes data-xyv-locked display role aria-label aria-hidden " + geometry).Split(' ',StringSplitOptions.RemoveEmptyEntries);
        foreach (var a in e.Attributes())
        {
            if (a.IsNamespaceDeclaration) continue;
            if (a.Name.NamespaceName.Length == 0 && IsStyle(a.Name.LocalName)) _values[a.Name.LocalName]=a.Value;
            else if (a.Name.NamespaceName.Length != 0 || !allowed.Contains(a.Name.LocalName))
                throw new InvalidDataException($"暂不支持 SVG 属性：{e.Name.LocalName}/{a.Name}。");
        }
        foreach (string part in ((string?)e.Attribute("style") ?? "").Split(';',StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var pair = part.Split(':',2,StringSplitOptions.TrimEntries);
            if (pair.Length!=2 || !IsStyle(pair[0])) throw new InvalidDataException($"暂不支持 SVG style：{part}。");
            _values[pair[0]]=pair[1];
        }
        string visibility=Get("visibility","visible").Trim();
        if (visibility=="inherit") visibility=parent?.Get("visibility","visible") ?? "visible";
        if (visibility is not ("visible" or "hidden" or "collapse"))
            throw new InvalidDataException($"无效 SVG visibility：{visibility}。");
        _values["visibility"]=visibility;
    }
    private static bool IsStyle(string key) => Inherited.Contains(key) || Local.Contains(key);
    public string Get(string name,string fallback) => _values.GetValueOrDefault(name,fallback);
    public double Number(string name,double fallback) => _values.TryGetValue(name,out string? value) ? SvgMeshReader.ReadNumber(value) : fallback;
    public double Alpha(string name) => Math.Clamp(Number(name,1),0,1);
    public bool IsVisible => Get("visibility","visible")=="visible";
}