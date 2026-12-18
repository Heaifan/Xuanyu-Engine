using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYR02S03B05TimeEvents
{
    private static XyrWorkflowStep Step(string id, params (string Key, string Value)[] args) =>
        new(id, args.ToDictionary(p => p.Key, p => p.Value));

    private static XyrWorkflowStep Emit(string id, string type, params (string Key, string Value)[] extra) =>
        Step(id, [("eventType", type), ("payload", """{"amount":5}"""), ("source", "none"), .. extra]);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void TimeAndEventsExecuteInAllModes(int mode)
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        Assert.Equal(7, registry.Instructions.Count(i => i.Category == XyrTimeEventInstructions.Category));
        XyrWorkflowStep[] steps = [
            Step("time.now", ("name", "now")), Step("time.delta", ("name", "delta")),
            Emit("event.publish", "immediate"),
            Emit("event.schedule", "delayed", ("delayTicks", "2"), ("name", "reservationId")),
            Emit("event.schedule", "cancelled", ("delayTicks", "2"), ("name", "discard")),
            Step("event.cancel", ("reservationId", "discard"), ("name", "cancelled")),
            Step("output", ("name", "now"), ("value", "now")),
            Step("output", ("name", "delta"), ("value", "delta")),
            Step("output", ("name", "cancelled"), ("value", "cancelled"))];
        Func<XyrMechanismContext, XyrMechanismResult> run = mode switch
        {
            0 => XyrWorkflowCompiler.Compile(steps, registry).Execute,
            1 => XyrCompiledWorkflowCompiler.Compile(steps, registry).Execute,
            _ => XyrCompiledWorkflowCompiler.CompilePartitioned(steps, registry).Execute
        };
        var session = new SimulationSession(new WorldScene());
        var events = new List<XyrEvent<XyrWorkflowEvent>>();
        XyrMechanismResult? result = null;
        session.RegisterMechanism(new XyrMechanismDefinition("writer"), 2, 0, ctx =>
        {
            var execution = run(ctx); result = execution; return execution;
        });
        session.Start(42);
        using var subscription = session.EventBus.Subscribe<XyrWorkflowEvent>(events.Add);
        session.Step(); session.Step();
        var actual = result ?? throw new InvalidOperationException("机制未执行。");
        Assert.Equal(2d, actual.Outputs["now"].AsNumber());
        Assert.Equal(2d, actual.Outputs["delta"].AsNumber());
        Assert.True(actual.Outputs["cancelled"].AsBoolean());
        Assert.Equal("immediate", Assert.Single(events).Data.EventType);
        Assert.Equal(5, events[0].Data.Payload.GetProperty("amount").GetInt32());
        Assert.Single(session.EventQueue.GetScheduledEvents());
        session.EnableHistory(8);
        session.Step(); session.Step();
        Assert.Contains(events, e => e.Data.EventType == "delayed" && e.Tick == 4);
        Assert.DoesNotContain(events, e => e.Data.EventType == "cancelled");
        var observed = events.Where(e => e.Tick == 4).ToArray();
        session.SetPaused(true); Assert.True(session.TryRestoreHistory(3));
        events.Clear(); session.Step();
        Assert.Equal(observed.Select(e => (e.Sequence, e.Tick, e.Data.EventType, e.Data.Payload.GetRawText())),
            events.Select(e => (e.Sequence, e.Tick, e.Data.EventType, e.Data.Payload.GetRawText())));
        session.Stop();
    }

    [Fact]
    public void EventEntryMustBeUniqueAndFirst()
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        var entry = Step("trigger.event", ("eventType", "alarm"));
        var periodic = Step("trigger.periodic", ("periodTicks", "1"), ("order", "0"));
        Assert.Throws<ArgumentException>(() => XyrWorkflowCompiler.Compile([entry, periodic], registry));
        Assert.Throws<ArgumentException>(() => XyrCompiledWorkflowCompiler.Compile([periodic, entry]));
    }
}