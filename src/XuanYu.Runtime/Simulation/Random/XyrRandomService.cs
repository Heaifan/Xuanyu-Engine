using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace XuanYu.Runtime;

public sealed class XyrRandomService
{
    private Dictionary<string, ulong> _states = new(StringComparer.Ordinal);
    public ulong Seed { get; }

    public XyrRandomService(ulong seed) => Seed = seed;

    public static ulong GenerateSeed()
    {
        Span<byte> bytes = stackalloc byte[8];
        RandomNumberGenerator.Fill(bytes);
        return BinaryPrimitives.ReadUInt64LittleEndian(bytes);
    }

    public XyrRandomStream GetStream(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return new XyrRandomStream(this, id);
    }

    public XyrRandomState CaptureState() => new(Seed,
        new Dictionary<string, ulong>(_states, StringComparer.Ordinal));

    public void RestoreState(XyrRandomState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Seed != Seed) throw new ArgumentException("随机种子不匹配。", nameof(state));
        ArgumentNullException.ThrowIfNull(state.Streams);
        var restored = new Dictionary<string, ulong>(StringComparer.Ordinal);
        foreach (var (id, value) in state.Streams)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(id);
            restored.Add(id, value);
        }
        _states = restored;
    }

    internal ulong Next(string id)
    {
        if (!_states.TryGetValue(id, out ulong state)) state = DeriveState(id);
        unchecked
        {
            state += 0x9E3779B97F4A7C15UL;
            _states[id] = state;
            ulong z = (state ^ (state >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }

    private ulong DeriveState(string id)
    {
        byte[] bytes = new byte[8 + Encoding.UTF8.GetByteCount(id)];
        BinaryPrimitives.WriteUInt64LittleEndian(bytes, Seed);
        Encoding.UTF8.GetBytes(id.AsSpan(), bytes.AsSpan(8));
        return BinaryPrimitives.ReadUInt64LittleEndian(SHA256.HashData(bytes));
    }
}