using XuanYu.Core.Xyl;
using XuanYu.World;
using XuanYu.World.Xys;

namespace XuanYu.Runtime;

public sealed class XyrXysValueBinding
{
    private readonly XysComponent _component;
    private readonly XysField _field;
    private readonly TypeCode _type;

    public XyrXysValueBinding(XysComponent component, string fieldId)
    {
        _component = component;
        _field = component.Fields[fieldId];
        _type = Type.GetTypeCode(_field.Type.ValueType);
        if (_type is not (TypeCode.Boolean or TypeCode.SByte or TypeCode.Byte or
            TypeCode.Int16 or TypeCode.UInt16 or TypeCode.Int32 or TypeCode.UInt32 or
            TypeCode.Single or TypeCode.Double))
            throw new NotSupportedException($"属性 {_field.Id} 无法无损映射至 XYL 数值类型。");
    }

    public XylValue Read(WorldScene world, Guid entity)
    {
        if (_type == TypeCode.Double)
            return XylValue.FromNumber(world.GetXysValue<double>(entity, _component.Schema.Id, _field.Id));

        object value = world.ReadXysField(entity, _component, _field)!;
        return _type == TypeCode.Boolean ? XylValue.FromBoolean((bool)value) :
            XylValue.FromNumber(Convert.ToDouble(value));
    }

    public void Write(WorldScene world, Guid entity, XylValue value)
    {
        if (_type == TypeCode.Double)
        {
            world.SetXysValue(entity, _component.Schema.Id, _field.Id, value.AsNumber());
            return;
        }
        world.WriteXysField(entity, _component, _field, ConvertValue(value));
    }

    private object ConvertValue(XylValue value)
    {
        if (_type == TypeCode.Boolean) return value.AsBoolean();
        double number = value.AsNumber();
        if (_type == TypeCode.Single)
        {
            float single = (float)number;
            if (!float.IsFinite(single)) throw new OverflowException("数值超出 Float32 范围。");
            return single;
        }
        if (Math.Truncate(number) != number)
            throw new InvalidOperationException("不能将非整数直接写入整数属性。");
        return _type switch
        {
            TypeCode.SByte => (object)checked((sbyte)number),
            TypeCode.Byte => (object)checked((byte)number),
            TypeCode.Int16 => (object)checked((short)number),
            TypeCode.UInt16 => (object)checked((ushort)number),
            TypeCode.Int32 => (object)checked((int)number),
            TypeCode.UInt32 => (object)checked((uint)number),
            _ => throw new InvalidOperationException("未知整数属性类型。")
        };
    }
}