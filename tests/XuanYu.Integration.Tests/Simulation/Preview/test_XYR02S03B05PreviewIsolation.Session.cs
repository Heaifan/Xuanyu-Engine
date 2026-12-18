using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.Integration.Tests;

public sealed partial class test_XYR02S03B05PreviewIsolation
{
    [Fact]
    public void PreviewEventsAndCurrentDraftLeaveFormalHistoryUnchanged()
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        var world = new WorldScene();
        var draft = new XyrWorkflowDraft();
        draft.Load([Step("output", ("name", "result"), ("value", "75"))]);
        var session = new SimulationSession(world);
        session.RegisterWorkflow(new("正式机制"), 1, 0, draft.Steps, registry);
        session.Start(42);
        try
        {
            session.EnableHistory(8);
            session.Step();
            var events = new List<XyrEvent<XyrWorkflowEvent>>();
            using var subscription = session.EventBus.Subscribe<XyrWorkflowEvent>(events.Add);
            var random = session.Random.GetStream("mechanism/工作流试运行");
            var reference = new XyrRandomService(42).GetStream("mechanism/工作流试运行");
            Assert.Equal(reference.NextUInt64(), random.NextUInt64());
            draft.Load([Step("event.publish", ("eventType", "probe"), ("payload", "{}"), ("source", "none")),
                Step("time.now", ("name", "now")), Step("output", ("name", "tick"), ("value", "now")),
                Step("output", ("name", "result"), ("value", "125"))]);
            var trace = new XyrWorkflowTrace();
            var result = XyrWorkflowPreview.Run(draft, registry, trace);
            Assert.Equal(125d, result.Result.Outputs["result"].AsNumber());
            Assert.Equal(1d, result.Result.Outputs["tick"].AsNumber());
            Assert.Equal(4, trace.Entries.Count);
            Assert.Empty(events);
            Assert.Empty(session.EventQueue.GetScheduledEvents());
            Assert.Equal(reference.NextUInt64(), random.NextUInt64());
            Assert.Equal(1L, session.TickCount);
            Assert.Equal(75d, Assert.Single(session.MechanismHistory).Result.Outputs["result"].AsNumber());
            session.Step();
            Assert.Equal(new long[] { 1, 2 }, session.MechanismHistory.Select(e => e.Tick));
            Assert.All(session.MechanismHistory, e => Assert.Equal(75d, e.Result.Outputs["result"].AsNumber()));
        }
        finally { session.Stop(); }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void PreviewRandomDrawsLeaveFormalStreamUnchanged(int kind)
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        var draws = new List<ulong>();
        string? streamId = null;
        registry.Register(new("test.random", "随机探针", "测试", [], false,
            (frame, _) =>
            {
                streamId = "mechanism/" + frame.Context.Definition.Id;
                draws.Add(frame.Context.Random.NextUInt64());
            }));
        var draft = new XyrWorkflowDraft();
        draft.Load([Step("test.random"), Step("test.random")]);
        var session = new SimulationSession(new WorldScene());
        session.Start(42);
        try
        {
            var pauses = new List<Guid>();
            var trace = kind == 0 ? null : kind == 1 ? new XyrWorkflowTrace() :
                new XyrWorkflowTrace(new XyrWorkflowDebugger([draft.Steps[1].Id], (_, entry) =>
                {
                    pauses.Add(entry.StepId);
                    return XyrWorkflowDebugCommand.Continue;
                }, CancellationToken.None));
            var mode = XyrWorkflowExecutionMode.Compiled;
            var before = session.Random.CaptureState();
            XyrWorkflowPreview.Run(draft, registry, trace, m => mode = m);
            Assert.Equal(kind == 0 ? XyrWorkflowExecutionMode.Interpreted : XyrWorkflowExecutionMode.Traced, mode);
            Assert.NotNull(streamId);
            var reference = new XyrRandomService(42).GetStream(streamId!);
            Assert.Equal(new[] { reference.NextUInt64(), reference.NextUInt64() }, draws.ToArray());
            Assert.Equal(before.Streams.Count, session.Random.CaptureState().Streams.Count);
            var formal = session.Random.GetStream(streamId!);
            Assert.Equal(draws[0], formal.NextUInt64());
            Assert.Equal(draws[1], formal.NextUInt64());
            Assert.Equal(kind == 2 ? draft.Steps.Select(step => step.Id).ToArray() : Array.Empty<Guid>(), pauses.ToArray());
            Assert.Equal(0L, session.TickCount);
        }
        finally { session.Stop(); }
    }
}