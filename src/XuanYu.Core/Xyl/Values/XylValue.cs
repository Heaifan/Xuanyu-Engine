namespace XuanYu.Core.Xyl;

public readonly record struct XylValue
{
    private readonly double _number;
    private readonly bool _boolean;
    public bool IsBoolean { get; }

    private XylValue(double number, bool boolean, bool isBoolean)
    {
        _number = number;
        _boolean = boolean;
        IsBoolean = isBoolean;
    }

    public static XylValue FromNumber(double value) => NumberAt(value, -1);
    public static XylValue FromBoolean(bool value) => new(0, value, true);
    public double AsNumber() => RequireNumber(-1);
    public bool AsBoolean() => RequireBoolean(-1);

    internal static XylValue NumberAt(double value, int position)
    {
        if (!double.IsFinite(value))
            throw new XylException("数值必须为有限数。", position);
        return new XylValue(value, false, false);
    }

    internal static double RequireFiniteNumber(double value, int position) => double.IsFinite(value)
        ? value
        : throw new XylException("数值必须为有限数。", position);

    internal double RequireNumber(int position) => IsBoolean
        ? throw new XylException("需要数值，不能使用布尔值。", position)
        : _number;

    internal bool RequireBoolean(int position) => IsBoolean
        ? _boolean
        : throw new XylException("需要布尔值，不能使用数值。", position);
}