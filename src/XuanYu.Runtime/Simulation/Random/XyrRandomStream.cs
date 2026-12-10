namespace XuanYu.Runtime;

public readonly struct XyrRandomStream
{
    private readonly XyrRandomService _owner;
    private readonly string _id;

    internal XyrRandomStream(XyrRandomService owner, string id)
    {
        _owner = owner;
        _id = id;
    }

    public ulong NextUInt64() => _owner.Next(_id);
    public double NextDouble() => (NextUInt64() >> 11) * (1.0 / (1UL << 53));
    public int NextInt32(int maxExclusive) => NextInt32(0, maxExclusive);

    public int NextInt32(int minInclusive, int maxExclusive)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(maxExclusive, minInclusive);
        ulong bound = (ulong)((long)maxExclusive - minInclusive);
        // 拒绝低端余数区间，使剩余样本数量为 bound 的整数倍。
        ulong threshold = unchecked(0UL - bound) % bound;
        ulong value;
        do { value = NextUInt64(); } while (value < threshold);
        return (int)(minInclusive + (long)(value % bound));
    }
}