namespace XuanYu.World.Zoc;

public readonly record struct ZocCell(long X, long Y)
{
    public IEnumerable<ZocCell> Neighbors()
    {
        yield return new(X - 1, Y);
        yield return new(X + 1, Y);
        yield return new(X, Y - 1);
        yield return new(X, Y + 1);
    }
}