using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

public sealed class XyrVariableSlots
{
    private readonly XyrVariableSlotLayout _layout;
    private readonly XylValue?[] _values;

    internal XyrVariableSlots(XyrVariableSlotLayout layout)
    {
        _layout = layout;
        _values = new XylValue?[layout.Count];
    }

    public XylValue Read(int index, int position) => _values[index] is { } value
        ? value
        : throw new XylException($"未定义变量：{_layout.NameOf(index)}", position);

    public void Write(int index, XylValue value) => _values[index] = value;
}