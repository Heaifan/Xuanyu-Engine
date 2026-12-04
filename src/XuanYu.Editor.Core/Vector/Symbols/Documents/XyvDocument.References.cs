using System.Numerics;
using System.Xml.Linq;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    private const string ReferenceAttribute = "data-xya-ref";
    public Guid? ReferenceId(int index) => ReadReference(Node(_state.Root,index));
    public IReadOnlyList<Guid> ReferenceIds => ReadReferences(_state.Root);
    internal static Guid[] ReadReferences(XElement root) => EditableNodes(root)
        .Select(ReadReference).OfType<Guid>().Distinct().ToArray();
    private static Guid? ReadReference(XElement node) => node.Attribute(ReferenceAttribute) is { } a
        ? Guid.Parse(a.Value) : null;

    public int AddReference(VectorAssetLibrary library, Guid assetId, XyvPoint? center = null, Guid? owner = null)
    {
        if (SymbolKind != SymbolDocumentKind.Composite) throw new InvalidOperationException("请先新建复合符号。");
        var active = new HashSet<Guid>(); if (owner is { } own) active.Add(own);
        string key = "xya_" + Guid.NewGuid().ToString("N");
        var (path,source) = new ReferenceLoad(library,active).Read(assetId);
        if (!source.Descendants().Any(XyvSvgAnimationReader.IsAnimation))
        {
            var previous = EditableNodes(_state.Root).FirstOrDefault(n=>ReadReference(n)==assetId && !HasReferenceOverrides(n));
            if (previous is not null) key = ((string)previous.Attribute("href")!)[1..];
        }
        var box = SvgMeshReader.ReadViewBox((string?)source.Attribute("viewBox") ?? "");
        var target = center ?? new XyvPoint(ViewBox.CenterX,ViewBox.CenterY);
        var group = ReferenceGeometry(source,key);
        if (!Matrix3x2.Invert(EffectiveMatrix(_state.Root),out var inverse))
            throw new InvalidOperationException("目标根变换不可逆。");
        var delta = Matrix3x2.CreateTranslation((float)(target.X-box.CenterX),(float)(target.Y-box.CenterY))*inverse;
        Guid layerId = Guid.NewGuid();
        Edit(root =>
        {
            SetReferenceDefinition(root,group);
            var node = new XElement(Ns+"use",new XAttribute("href","#"+key),
                new XAttribute(ReferenceAttribute,assetId.ToString("D")),new XAttribute(IdentityAttribute,layerId.ToString("N")),
                new XElement(Ns+"title",Path.GetFileNameWithoutExtension(path)));
            SetMatrix(node,delta); root.Add(node);
        });
        return IndexOf(layerId);
    }

    public bool RefreshReferences(VectorAssetLibrary library, Guid? owner = null)
    {
        if (ReferenceIds.Count == 0) return false;
        var root = new XElement(_state.Root);
        var active = new HashSet<Guid>(); if (owner is { } id) active.Add(id);
        ResolveReferences(root,new ReferenceLoad(library,active));
        return Commit(root);
    }

    public XyvDocument CreateStandaloneSnapshot()
    {
        if(Animations.Count>0 && _state.Root.Descendants().Attributes(InstanceClipAttribute).Any())
            throw new InvalidOperationException("动态裁剪请导出当前帧，完整动画的标准 SVG 裁剪导出尚不支持。");
        var copy = CreateExportPreview();
        copy.ApplySource(MaterializeInstanceClips(_state.Root).ToString());
        copy.Edit(root =>
        {
            foreach (var a in root.Descendants().Attributes().Where(a=>a.Name.LocalName is ReferenceAttribute or ReferenceOffsetsAttribute or SourcePathAttribute or StrokeSpaceAttribute or ClockAttribute).ToArray()) a.Remove();
            SetAssetKind(root, SymbolDocumentKind.None);
        });
        copy._detachedPreview=false; return copy;
    }

    public void DetachReference(int index)
    {
        Edit(root =>
        {
            var node = Node(root,index);
            if (ReadReference(node) is null) throw new InvalidOperationException("请选择资产引用图层。");
            var source = CachedGeometry(root,node);
            var fragment = new XElement(Ns+"svg",new XElement(source));
            RemapClipboardIds(fragment);
            var group = new XElement(Ns+"g",node.Attributes().Where(a=>a.Name.LocalName is not
                ("href" or "x" or "y" or ReferenceAttribute or ReferenceOffsetsAttribute or StrokeSpaceAttribute or ClockAttribute)),node.Elements(Ns+"title"));
            var inner = fragment.Elements().Single();
            inner.DescendantsAndSelf().Attributes(SourcePathAttribute).Remove();
            double x = SvgMeshReader.ReadNumber((string?)node.Attribute("x") ?? "0");
            double y = SvgMeshReader.ReadNumber((string?)node.Attribute("y") ?? "0");
            group.Add(new XElement(Ns+"g",new XAttribute("transform",FormattableString.Invariant($"translate({x} {y})")),inner));
            node.ReplaceWith(group);
        });
    }
}