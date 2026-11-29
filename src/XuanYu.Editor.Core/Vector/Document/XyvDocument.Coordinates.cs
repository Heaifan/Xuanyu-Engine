using System.Numerics;
using System.Xml.Linq;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    private static Matrix3x2 EffectiveMatrix(XElement node)
    {
        var m = SvgMeshReader.ReadTransform(node);
        if ((string?)node.Attribute("transform-origin") is not { } origin) return m;
        var p = SvgMeshReader.ReadNumbers(origin);
        return Matrix3x2.CreateTranslation(-p[0],-p[1]) * m * Matrix3x2.CreateTranslation(p[0],p[1]);
    }
    private static Matrix3x2 ParentMatrix(XElement node)
    {
        var matrix = Matrix3x2.Identity;
        foreach (var parent in node.Ancestors()) matrix *= EffectiveMatrix(parent);
        return matrix;
    }
    private static string MatrixText(Matrix3x2 m) => FormattableString.Invariant($"matrix({m.M11} {m.M12} {m.M21} {m.M22} {m.M31} {m.M32})");
    private static void SetMatrix(XElement node, Matrix3x2 matrix)
    {
        node.SetAttributeValue("transform-origin",null);
        node.SetAttributeValue("transform",matrix.IsIdentity ? null : MatrixText(matrix));
    }
    public XyvPoint? Pivot(int index)
    {
        var node = Node(_state.Root,index);
        if ((string?)node.Attribute(PivotAttribute) is not { } text) return SelectionFrame(index)?.Center;
        var p = SvgMeshReader.ReadNumbers(text);
        return Project(new(p[0],p[1]), EffectiveMatrix(node)*ParentMatrix(node));
    }
    public void SetPivot(int index, XyvPoint position) => Edit(root =>
    {
        var node = Node(root,index);
        var local = ToLocal(node,position);
        node.SetAttributeValue(PivotAttribute,FormattableString.Invariant($"{local.X} {local.Y}"));
    });
    private static XyvPoint ToLocal(XElement node,XyvPoint p)
    {
        if (!Matrix3x2.Invert(EffectiveMatrix(node)*ParentMatrix(node),out var inverse))
            throw new InvalidOperationException("图层变换不可逆。");
        return Project(p,inverse);
    }
    private static XyvPoint Project(XyvPoint p,Matrix3x2 m)
    {
        var v = Vector2.Transform(new((float)p.X,(float)p.Y),m); return new(v.X,v.Y);
    }
}