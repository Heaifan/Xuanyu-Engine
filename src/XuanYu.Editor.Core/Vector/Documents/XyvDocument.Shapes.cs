using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    public void AddRectangle(float x, float y, float width, float height) => Edit(root =>
        root.Add(new XElement(Ns + "rect", new XAttribute("x", x), new XAttribute("y", y),
            new XAttribute("width", width), new XAttribute("height", height),
            new XAttribute("fill", "#2078da"), new XAttribute("stroke", "#26374a"))));

    public void AddCircle(float x, float y, float radius) => Edit(root =>
        root.Add(new XElement(Ns + "circle", new XAttribute("cx", x), new XAttribute("cy", y),
            new XAttribute("r", radius), new XAttribute("fill", "#2078da"),
            new XAttribute("stroke", "#26374a"))));

    public void AddLine(float x1, float y1, float x2, float y2) => Edit(root =>
        root.Add(new XElement(Ns + "line", new XAttribute("x1", x1), new XAttribute("y1", y1),
            new XAttribute("x2", x2), new XAttribute("y2", y2),
            new XAttribute("fill", "none"), new XAttribute("stroke", "#26374a"),
            new XAttribute("stroke-width", 1))));

    public void SetPaint(int index, string fill, string stroke, float width) => Edit(root =>
    {
        var node = Node(root, index);
        if ((string?)node.Attribute("style") is { } style)
        {
            string[] names = ["fill", "stroke", "stroke-width"];
            var remaining = style.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(entry => !names.Contains(entry.Split(':', 2)[0].Trim())).ToArray();
            node.SetAttributeValue("style", remaining.Length == 0 ? null : string.Join(';', remaining));
        }
        node.SetAttributeValue("fill", fill);
        node.SetAttributeValue("stroke", stroke);
        node.SetAttributeValue("stroke-width", width);
    });

    public void Translate(int index, float x, float y)
    {
        if (_compileVisual is not null) { TransformLayer(index,System.Numerics.Matrix3x2.CreateTranslation(x,y)); return; }
        Edit(root =>
        {
            if (x == 0 && y == 0) return;
            var node=Node(root,index);
            string old=(string?)node.Attribute("transform") ?? "";
            node.SetAttributeValue("transform",$"{FormattableString.Invariant($"translate({x} {y})")} {old}".TrimEnd());
        });
    }

    public void Delete(int index) => Edit(root => Node(root, index).Remove());

    public void BringToFront(int index) => Edit(root =>
    {
        RequireLayerEditable(index);
        var node = Node(root, index);
        var parent = node.Parent!;
        if (ReferenceEquals(node, parent.Elements().Where(IsLayerElement).Last())) return;
        node.Remove(); parent.Add(node);
    });
    public string PaintValue(int index,string name)
    {
        foreach(var node in Node(_state.Root,index).AncestorsAndSelf())
        {
            var declaration=PaintDeclarations(node).LastOrDefault(s=>s.Split(':',2)[0].Trim()==name);
            if(declaration is not null) return declaration.Split(':',2)[1].Trim();
            if(node.Attribute(name) is { } a) return a.Value;
        }
        return name switch { "fill"=>"black", "stroke"=>"none", _=>"1" };
    }

    public void SetPaintValue(int index,string name,string value)=>Edit(root=>
    {
        var node=Node(root,index);
        var rest=PaintDeclarations(node).Where(s=>s.Split(':',2)[0].Trim()!=name).ToArray();
        node.SetAttributeValue("style",rest.Length==0?null:string.Join(';',rest));
        node.SetAttributeValue(name,value);
    });
    private static string[] PaintDeclarations(XElement node)=>((string?)node.Attribute("style")??"")
        .Split(';',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
}