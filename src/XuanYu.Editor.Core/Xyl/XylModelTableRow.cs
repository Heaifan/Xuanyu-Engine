using System.Globalization;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public sealed record XylModelTableRow(string Name, string Value, string Unit = "",
    string Description = "", bool IsBooleanOutput = false)
{
    public XylModelParameter ToParameter()
    {
        XylValue value;
        if (bool.TryParse(Value, out bool boolean)) value = XylValue.FromBoolean(boolean);
        else if (double.TryParse(Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
            && double.IsFinite(number)) value = XylValue.FromNumber(number);
        else throw new FormatException($"参数 {Name} 的默认值必须为有限数值或 true / false。");
        return new(Name, value, Unit, Description);
    }

    public XylModelOutput ToOutput() => new(Name, Value, IsBooleanOutput, Unit, Description);
}