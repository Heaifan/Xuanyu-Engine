using XuanYu.Runtime;
using Xunit;
using Xunit.Abstractions;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYR01R02C01Dispatch(ITestOutputHelper output)
{
    [Fact]
    public void NestedPublicationsDrainInSequenceOrder()
    {
        var bus = new XyrEventBus();
        var calls = new List<string>();
        using var a = bus.Subscribe<int>(e =>
        {
            calls.Add($"甲:{e.Sequence}");
            if (e.Data == 1)
            {
                bus.Publish(e.Tick, null, 2);
                bus.Publish(e.Tick, null, 3);
            }
            if (e.Data == 2)
                bus.Publish(e.Tick, null, 4);
        });
        using var b = bus.Subscribe<int>(e => calls.Add($"乙:{e.Sequence}"));
        bus.Publish(0, null, 1);
        Assert.Equal(new[] { "甲:1", "乙:1", "甲:2", "乙:2", "甲:3", "乙:3", "甲:4", "乙:4" }, calls);
        output.WriteLine("嵌套事件分发：" + string.Join(" -> ", calls));
    }

    [Fact]
    public void SubscriptionChangesApplyToLaterEvents()
    {
        var bus = new XyrEventBus();
        var calls = new List<string>();
        IDisposable? second = null;
        IDisposable? third = null;
        using var first = bus.Subscribe<int>(e =>
        {
            calls.Add($"甲:{e.Data}");
            if (e.Data != 1)
                return;
            second!.Dispose();
            third = bus.Subscribe<int>(next => calls.Add($"丙:{next.Data}"));
            bus.Publish(e.Tick, null, 2);
        });
        using (second = bus.Subscribe<int>(e => calls.Add($"乙:{e.Data}")))
            bus.Publish(0, null, 1);
        third?.Dispose();
        Assert.Equal(new[] { "甲:1", "乙:1", "甲:2", "丙:2" }, calls);
    }

    [Fact]
    public void HandlerFailurePropagatesAndDiscardsPendingEvents()
    {
        var bus = new XyrEventBus();
        var calls = new List<int>();
        using var first = bus.Subscribe<int>(e =>
        {
            if (e.Data != 1)
                return;
            bus.Publish(e.Tick, null, 2);
            throw new InvalidOperationException("测试事件处理失败。");
        });
        using var second = bus.Subscribe<int>(e => calls.Add(e.Data));
        var error = Assert.Throws<InvalidOperationException>(() => bus.Publish(0, null, 1));
        Assert.Equal("测试事件处理失败。", error.Message);
        Assert.Empty(calls);
        Assert.Equal(3L, bus.Publish(0, null, 3).Sequence);
        Assert.Equal(new[] { 3 }, calls);
        output.WriteLine("处理失败显式传播，待分发事件清除，序号不回退。");
    }
}