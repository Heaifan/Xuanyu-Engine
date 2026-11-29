using System.Numerics;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    public XyvDocument CreateEditPreview() => _compileVisual is { } compiler
        ? new XyvDocument(compiler) { _state = this._state } : new XyvDocument { _state = this._state };

    internal void PlaceNewLayerInDocumentSpace(int index)
    {
        var parent = SvgMeshReader.RootTransform(_state.Root);
        if (parent.IsIdentity) return;
        if (!Matrix3x2.Invert(parent, out var inverse))
            throw new InvalidOperationException("SVG 根变换不可逆，不能绘制图元。");
        TransformLayer(index, inverse);
    }

    public void TransformLayer(int index, Matrix3x2 delta)
    {
        if (delta.IsIdentity) return;
        var parent = ParentMatrix(Node(_state.Root,index));
        if (!Matrix3x2.Invert(parent, out var inverse))
            throw new InvalidOperationException("SVG 根变换不可逆，不能进行对象变换。");
        var m = parent * delta * inverse;
        Edit(root =>
        {
            var node = Node(root, index);
            if (_compileVisual is not null && (string?)node.Attribute("transform-origin") is { } origin)
            {
                var p = SvgMeshReader.ReadNumbers(origin);
                m = Matrix3x2.CreateTranslation(p[0], p[1]) * m * Matrix3x2.CreateTranslation(-p[0], -p[1]);
            }
            string matrix = FormattableString.Invariant($"matrix({m.M11} {m.M12} {m.M21} {m.M22} {m.M31} {m.M32})");
            string old = (string?)node.Attribute("transform") ?? "";
            node.SetAttributeValue("transform", $"{matrix} {old}".TrimEnd());
        });
    }
}