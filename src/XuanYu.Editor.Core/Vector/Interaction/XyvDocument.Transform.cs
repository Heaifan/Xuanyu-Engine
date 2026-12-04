using System.Numerics;
using System.Xml.Linq;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    public XyvDocument CreateEditPreview() => _compileVisual is { } compiler
        ? new XyvDocument(compiler) { _state = this._state } : new XyvDocument { _state = this._state };

    private XyvDocument CreateExportPreview()
    {
        var copy = CreateEditPreview(); copy._detachedPreview = true; return copy;
    }

    internal void PlaceNewLayerInDocumentSpace(int index)
    {
        var parent = SvgMeshReader.RootTransform(_state.Root);
        if (parent.IsIdentity) return;
        if (!Matrix3x2.Invert(parent, out var inverse))
            throw new InvalidOperationException("SVG 根变换不可逆，不能绘制图元。");
        TransformLayer(index, inverse);
    }

    public void TransformLayer(int index, Matrix3x2 delta, bool lockStroke = false)
    {
        if (delta.IsIdentity) return;
        Edit(root =>
        {
            var node = Node(root,index);
            if (lockStroke) LockScaleStrokes(root,node);
            ApplyLayerDelta(node,delta);
        });
    }

    public void TransformLayers(IReadOnlyList<int> indices, Matrix3x2 delta, bool lockStroke = false)
    {
        if (delta.IsIdentity || indices.Count == 0) return;
        Edit(root =>
        {
            var nodes = Nodes(root).ToArray();
            var selected = indices.Select(i => nodes[i]).ToHashSet();
            PromoteCompleteClipGroups(selected);
            // 父组和子层同时选中时，子层随父组变换，不再重复应用一次。
            foreach (var node in nodes.Where(n => selected.Contains(n) && !n.Ancestors().Any(selected.Contains)))
            {
                if (lockStroke) LockScaleStrokes(root,node);
                ApplyLayerDelta(node,delta);
            }
        });
    }

    private void ApplyLayerDelta(XElement node, Matrix3x2 delta)
    {
        var parent = ParentMatrix(node);
        if (!Matrix3x2.Invert(parent, out var inverse))
            throw new InvalidOperationException("SVG 父级变换不可逆，不能进行对象变换。");
        var m = parent * delta * inverse;
        if (_compileVisual is not null && (string?)node.Attribute("transform-origin") is { } origin)
        {
            var p = SvgMeshReader.ReadNumbers(origin);
            m = Matrix3x2.CreateTranslation(p[0], p[1]) * m * Matrix3x2.CreateTranslation(-p[0], -p[1]);
        }
        string old = (string?)node.Attribute("transform") ?? "";
        // 保留动画目标原有变换表达；静态变换按 SVG 的矩阵顺序合并。
        if (HasAnimation(node))
            node.SetAttributeValue("transform", $"{MatrixText(m)} {old}".TrimEnd());
        else
        {
            var merged = SvgMeshReader.ReadTransform(old) * m;
            node.SetAttributeValue("transform", merged.IsIdentity ? null : MatrixText(merged));
        }
    }
}