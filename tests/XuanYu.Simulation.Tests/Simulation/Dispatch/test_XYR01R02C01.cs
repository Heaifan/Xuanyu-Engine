using XuanYu.Runtime;
using Xunit;
using Xunit.Abstractions;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYR01R02C01(ITestOutputHelper output)
{
    [Fact]
    public void PublishPreservesEnvelopeAndSequence()
    {
        var bus = new XyrEventBus();
        var source = Guid.Parse("00000000-0000-0000-0000-000000000001");
        XyrEvent<int> received = default;
        using var subscription = bus.Subscribe<int>(value => received = value);
        var first = bus.Publish(30, source, 42);
        Assert.Equal(first, received);
        Assert.Equal(1L, first.Sequence);
        Assert.Equal(30L, first.Tick);
        Assert.Equal<Guid?>(source, first.SourceId);
        Assert.Equal(42, first.Data);
        var second = bus.Publish(30, null, "无人订阅");
        Assert.Equal(2L, second.Sequence);
        Assert.Null(second.SourceId);
        Assert.Equal(2L, bus.LastSequence);
        output.WriteLine("事件信封与连续序号验证通过。");
    }

    [Fact]
    public void DispatchesExactTypeInRegistrationOrder()
    {
        var bus = new XyrEventBus();
        var calls = new List<string>();
        using var a = bus.Subscribe<int>(e => calls.Add($"甲:{e.Data}"));
        using var b = bus.Subscribe<string>(e => calls.Add($"文本:{e.Data}"));
        using var c = bus.Subscribe<int>(e => calls.Add($"乙:{e.Data}"));
        bus.Publish(0, null, 7);
        bus.Publish(0, null, "开始");
        Assert.Equal(new[] { "甲:7", "乙:7", "文本:开始" }, calls);
        output.WriteLine(string.Join(" -> ", calls));
    }

    [Fact]
    public void DuplicateSubscriptionsCanBeRemovedIndependently()
    {
        var bus = new XyrEventBus();
        var calls = new List<int>();
        Action<XyrEvent<int>> handler = e => calls.Add(e.Data);
        using var first = bus.Subscribe(handler);
        using var second = bus.Subscribe(handler);
        bus.Publish(0, null, 1);
        first.Dispose();
        first.Dispose();
        bus.Publish(0, null, 2);
        second.Dispose();
        bus.Publish(0, null, 3);
        Assert.Equal(new[] { 1, 1, 2 }, calls);
    }

    [Fact]
    public void BusesHaveIndependentState()
    {
        var first = new XyrEventBus();
        var second = new XyrEventBus();
        var calls = 0;
        using var subscription = first.Subscribe<int>(_ => calls++);
        Assert.Equal(1L, second.Publish(0, null, 1).Sequence);
        Assert.Equal(0, calls);
        Assert.Equal(1L, first.Publish(0, null, 2).Sequence);
        Assert.Equal(1, calls);
    }

    [Fact]
    public void RejectsInvalidInputBeforeAllocatingSequence()
    {
        var bus = new XyrEventBus();
        Assert.Throws<ArgumentOutOfRangeException>(() => bus.Publish(-1, null, 1));
        Assert.Throws<ArgumentNullException>(() => bus.Publish<string>(0, null, null!));
        Assert.Throws<ArgumentNullException>(() => bus.Subscribe<int>(null!));
        Assert.Equal(0L, bus.LastSequence);
    }
}