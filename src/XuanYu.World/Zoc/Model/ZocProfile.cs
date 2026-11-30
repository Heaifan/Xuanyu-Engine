namespace XuanYu.World.Zoc;

public readonly record struct ZocProfile(
    double LinkDistance, double Radius, double CellSize)
{
    internal void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(LinkDistance);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Radius);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(CellSize);
        if (!double.IsFinite(LinkDistance) || !double.IsFinite(Radius) ||
            !double.IsFinite(CellSize))
            throw new ArgumentException("区域参数必须为有限数值。");
    }
}