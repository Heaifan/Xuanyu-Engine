using Xunit;
using XuanYu.Runtime;
using XuanYu.World;

namespace XuanYu.World.Tests;

public sealed class test_XYR01R01C02
{
    [Theory]
    [InlineData(10)]
    [InlineData(30)]
    [InlineData(60)]
    public void Frequency_ControlsTimeAndMechanismContext(int rate)
    {
        var session = new SimulationSession(new WorldScene(), rate);
        var calls = new List<XyrTickContext>();
        session.RegisterMechanism("second", rate, 0, calls.Add);
        session.Start();
        Assert.Equal((long)rate, session.Advance(TimeSpan.FromSeconds(1)));
        var call = Assert.Single(calls);
        Assert.Equal(rate, call.TickRate);
        Assert.Equal(1d, call.DeltaSeconds);
        Assert.Equal(1d, call.ElapsedSeconds);
        Assert.Equal(1d, session.ElapsedSeconds);
    }

    [Fact]
    public void ElapsedPartition_ProducesSameOrderedTicksAndRemainder()
    {
        var whole = new SimulationSession(new WorldScene());
        var split = new SimulationSession(new WorldScene());
        var a = new List<long>(); var b = new List<long>();
        whole.RegisterMechanism("two", 2, 0, c => a.Add(c.Tick));
        split.RegisterMechanism("two", 2, 0, c => b.Add(c.Tick));
        whole.Start(); split.Start();
        whole.SetSpeed(1.5m); split.SetSpeed(1.5m);
        whole.Advance(TimeSpan.FromMilliseconds(1001));
        for (int i = 0; i < 1001; i++) split.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Equal(45L, whole.TickCount);
        Assert.Equal(whole.TickCount, split.TickCount);
        Assert.Equal(whole.PendingTickUnits, split.PendingTickUnits);
        Assert.Equal(a.ToArray(), b.ToArray());
    }

    [Fact]
    public void PauseStepResume_PreserveRemainderAndSkipPausedTime()
    {
        var session = new SimulationSession(new WorldScene(), 10);
        var ticks = new List<long>();
        session.RegisterMechanism("each", 1, 0, c => ticks.Add(c.Tick));
        session.Start();
        Assert.Equal(0L, session.Advance(TimeSpan.FromMilliseconds(50)));
        Assert.Equal(5_000_000m, session.PendingTickUnits);
        session.SetPaused(true);
        Assert.Equal(0L, session.Advance(TimeSpan.FromHours(1)));
        session.Step();
        Assert.True(session.IsPaused);
        Assert.Equal(5_000_000m, session.PendingTickUnits);
        session.SetSpeed(2m); session.SetPaused(false);
        Assert.Equal(1L, session.Advance(TimeSpan.FromMilliseconds(25)));
        Assert.Equal(0m, session.PendingTickUnits);
        Assert.Equal(new[] { 1L, 2L }, ticks);
        Assert.Equal(0.2d, session.ElapsedSeconds);
    }

    [Fact]
    public void Restart_ResetsTimeControlWithoutChangingFrequency()
    {
        var session = new SimulationSession(new WorldScene(), 10);
        session.Start(); session.SetSpeed(5m);
        session.Advance(TimeSpan.FromMilliseconds(25));
        session.SetPaused(true); session.Stop(); session.Start();
        Assert.False(session.IsPaused);
        Assert.Equal(1m, session.Speed);
        Assert.Equal(0L, session.TickCount);
        Assert.Equal(0m, session.PendingTickUnits);
        Assert.Equal(10, session.TickRate);
    }

    [Fact]
    public void InvalidTimeControl_RejectsInputAtEntry()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SimulationSession(new WorldScene(), 0));
        var session = new SimulationSession(new WorldScene());
        Assert.Throws<InvalidOperationException>(() => session.SetPaused(true));
        Assert.Throws<InvalidOperationException>(() => session.Advance(TimeSpan.Zero));
        session.Start();
        Assert.Throws<ArgumentOutOfRangeException>(() => session.SetSpeed(0m));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.Advance(TimeSpan.FromTicks(-1)));
        Assert.Equal(0L, session.TickCount);
    }
}