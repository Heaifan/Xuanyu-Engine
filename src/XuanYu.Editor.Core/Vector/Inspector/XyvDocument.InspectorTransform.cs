using System.Numerics;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    public XyvInspectorTransform? InspectorTransform(int index)
    {
        if (Pivot(index) is not { } pivot) return null;
        var node = Node(_state.Root,index); var m = EffectiveMatrix(node);
        float sx = new Vector2(m.M11,m.M12).Length();
        float sy = MathF.CopySign(new Vector2(m.M21,m.M22).Length(),m.GetDeterminant());
        return new(pivot,MathF.Atan2(m.M12,m.M11)*180/MathF.PI,sx,sy);
    }

    public void SetInspectorTransform(int index,XyvTransformField field,float value)
    {
        if (!float.IsFinite(value)) throw new ArgumentException("请输入有限数值。");
        var current = InspectorTransform(index) ?? throw new InvalidOperationException("图层没有可用轴心。");
        if (field is XyvTransformField.X or XyvTransformField.Y)
        {
            float dx = field == XyvTransformField.X ? value-(float)current.Position.X : 0;
            float dy = field == XyvTransformField.Y ? value-(float)current.Position.Y : 0;
            TransformLayer(index,Matrix3x2.CreateTranslation(dx,dy)); return;
        }
        var node = Node(_state.Root,index);
        if (HasAnimation(node)) throw new InvalidOperationException("动画目标请在动画编辑器调整变换。");
        var m = EffectiveMatrix(node); var parent = ParentMatrix(node);
        if (!Matrix3x2.Invert(m*parent,out var inverse)) throw new InvalidOperationException("图层变换不可逆。");
        if (field == XyvTransformField.Rotation && value == current.Degrees ||
            field == XyvTransformField.ScaleX && value == current.ScaleX ||
            field == XyvTransformField.ScaleY && value == current.ScaleY) return;
        var localPivot = Vector2.Transform(new((float)current.Position.X,(float)current.Position.Y),inverse);
        var oldPivot = Vector2.Transform(localPivot,m);
        var next = AdjustBasis(m,current,field,value);
        var correction = oldPivot-Vector2.Transform(localPivot,next);
        next.Translation += correction;
        Edit(root =>
        {
            var target = Node(root,index);
            if (field is XyvTransformField.ScaleX or XyvTransformField.ScaleY) LockScaleStrokes(root,target);
            SetMatrix(target,next);
        });
    }

    private static Matrix3x2 AdjustBasis(Matrix3x2 m,XyvInspectorTransform current,XyvTransformField field,float value)
    {
        if (field == XyvTransformField.Rotation)
            return m*Matrix3x2.CreateRotation((value-current.Degrees)*MathF.PI/180);
        if (field == XyvTransformField.ScaleX && value>0 && current.ScaleX>0)
        {
            float ratio = value/current.ScaleX; m.M11*=ratio; m.M12*=ratio; return m;
        }
        if (field == XyvTransformField.ScaleY && value!=0 && current.ScaleY!=0)
        {
            float ratio = value/current.ScaleY; m.M21*=ratio; m.M22*=ratio; return m;
        }
        throw new InvalidOperationException("X 缩放必须为正，Y 缩放不得为零。");
    }

    public float LayerOpacity(int index)
    {
        var node = Node(_state.Root,index);
        string? style = PaintDeclarations(node).LastOrDefault(s=>s.Split(':',2)[0].Trim()=="opacity");
        string value = style?.Split(':',2)[1].Trim() ?? (string?)node.Attribute("opacity") ?? "1";
        return value.EndsWith('%') ? (float)SvgMeshReader.ReadNumber(value[..^1])/100 : (float)SvgMeshReader.ReadNumber(value);
    }
}

public enum XyvTransformField { X,Y,Rotation,ScaleX,ScaleY }
public readonly record struct XyvInspectorTransform(XyvPoint Position,float Degrees,float ScaleX,float ScaleY);