using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    internal void WriteTypedAsset(SymbolDocumentKind kind, Stream target)
    {
        var root = new XElement(_state.Root);
        if (kind == SymbolDocumentKind.Primitive)
        {
            if (ReadReferences(root).Length != 0) throw new InvalidOperationException("元素不能包含资产引用。");
            EnsureLayerIds(root);
        }
        else
        {
            var layers = EditableNodes(root).ToArray();
            if (ReadReferences(root).Length == 0 || layers.Any(n => n.Name != Ns+"g" &&
                (n.Name != Ns+"use" || ReadReference(n) is null)))
                throw new InvalidOperationException("组合只能保存元素或组合的引用，不允许直接保存几何图层。");
            // 解析缓存只在内存使用，组合文件从不携带源几何或源动画。
            root.Elements(Ns+"defs").Remove();
            var ids=root.Descendants().Attributes("id").Select(a=>"#"+a.Value).ToHashSet();
            if(root.Descendants().Attributes(InstanceClipAttribute).Any(a=>!ids.Contains(a.Value)))
                throw new InvalidOperationException("裁剪对象缺失，请一并导出或解除裁剪。");
            if (root.Descendants().Any(n => n.Name.Namespace != Ns ||
                n.Name.LocalName is not ("g" or "use" or "title" or "desc") && !XyvSvgAnimationReader.IsAnimation(n)) ||
                root.DescendantsAndSelf().Attributes().Any(a => a.Value.Contains("url(#", StringComparison.Ordinal)))
                throw new InvalidOperationException("组合不能依赖局部 SVG 资源，请在源元素中编辑资源。");
        }
        SetAssetKind(root, kind); root.Save(target);
    }
    private static void RequireEditableAnimation(XElement root,XElement animation)
    {
        var keys=EditableNodes(root).Where(n=>ReadReference(n) is not null)
            .Select(n=>(string?)n.Attribute("href")).ToHashSet();
        if (animation.Ancestors().Any(n=>n.Parent?.Name==Ns+"defs" && keys.Contains("#"+(string?)n.Attribute("id"))))
            throw new InvalidOperationException("这是引用的源动画，请打开源元素编辑；组合只保存自己的实例动画。");
    }
    internal static XElement ResolveAssetRoot(VectorAssetLibrary library, string path)
    {
        var id = library.GetOrCreateId(path);
        var root = library.ReadSource(id,path);
        ResolveReferences(root,new ReferenceLoad(library,[id]));
        return root;
    }
}