using System.Text.Json;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYR01R03Random
{
    [Fact]
    public void KnownSeed_HasStableReferenceSequence()
    {
        var stream = new XyrRandomService(42).GetStream("mechanism/weather");
        ulong[] expected = [0x8AE0B69771D14F4AUL, 0xFCFD8212A8396141UL,
            0xD75CE2D2684257B6UL, 0x2D3CE055A588BF64UL];
        Assert.Equal(expected, Enumerable.Range(0, 4).Select(_ => stream.NextUInt64()).ToArray());
    }

    [Fact]
    public void IndependentStreams_IgnoreCreationOrderAndOtherDraws()
    {
        var a = new XyrRandomService(42); var b = new XyrRandomService(42);
        var target = a.GetStream("生产"); var noise = a.GetStream("天气");
        var other = b.GetStream("天气"); var reference = b.GetStream("生产");
        for (int i = 0; i < 100; i++) noise.NextUInt64();
        Assert.Equal(reference.NextUInt64(), target.NextUInt64());
        Assert.Equal(reference.NextUInt64(), a.GetStream("生产").NextUInt64());
        Assert.NotEqual(target.NextUInt64(), other.NextUInt64());
        Assert.NotEqual(new XyrRandomService(43).GetStream("生产").NextUInt64(),
            new XyrRandomService(42).GetStream("生产").NextUInt64());
    }

    [Fact]
    public void Sampling_RespectsHalfOpenIntervalsAndFullSignedRange()
    {
        var stream = new XyrRandomService(0).GetStream("区间");
        for (int i = 0; i < 1000; i++)
        {
            double unit = stream.NextDouble();
            Assert.True(unit >= 0 && unit < 1);
            Assert.InRange(stream.NextInt32(-3, 4), -3, 3);
            Assert.Equal(0, stream.NextInt32(1));
            Assert.InRange(stream.NextInt32(int.MinValue, int.MaxValue), int.MinValue, int.MaxValue - 1);
        }
        Assert.Throws<ArgumentOutOfRangeException>(() => stream.NextInt32(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => stream.NextInt32(5, 5));
    }

    [Fact]
    public void Snapshot_JsonRoundTripRestoresAllStreamsAndExistingHandles()
    {
        var service = new XyrRandomService(ulong.MaxValue);
        var a = service.GetStream("机制/A"); a.NextUInt64();
        var saved = service.CaptureState();
        ulong expectedA = a.NextUInt64();
        var b = service.GetStream("机制/B"); ulong expectedB = b.NextUInt64();
        var restored = JsonSerializer.Deserialize<XyrRandomState>(JsonSerializer.Serialize(saved))!;
        var newService = new XyrRandomService(restored.Seed);
        newService.RestoreState(restored); service.RestoreState(restored);
        Assert.Equal(expectedA, a.NextUInt64()); Assert.Equal(expectedB, b.NextUInt64());
        Assert.Equal(expectedA, newService.GetStream("机制/A").NextUInt64());
        Assert.Equal(expectedB, newService.GetStream("机制/B").NextUInt64());
        Assert.Single(saved.Streams);
        Assert.Throws<ArgumentException>(() => new XyrRandomService(1).RestoreState(restored));
    }

    [Fact]
    public void Session_RestartWithActualSeedRepeatsMechanismSequence()
    {
        var session = new SimulationSession(new WorldScene()); var trace = new List<ulong>();
        session.RegisterMechanism("天气", 1, 0, c => trace.Add(c.Random.NextUInt64()));
        session.Start(); ulong seed = session.Random.Seed;
        session.Step(); session.Step(); var expected = trace.ToArray();
        session.Stop(); Assert.Throws<InvalidOperationException>(() => { _ = session.Random; });
        trace.Clear(); session.Start(seed); session.Step(); session.Step();
        Assert.Equal(expected, trace.ToArray());
    }
}