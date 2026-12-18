using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using XuanYu.World;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.Integration.Tests;

public sealed partial class test_XYR02S03B05PreviewIsolation
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DebugPauseAndCancellationDoNotAffectFormalSession(bool cancel)
    {
        var (world, entity, registry) = CreateWorld();
        var session = new SimulationSession(world);
        session.RegisterWorkflow(new("正式机制"), 1, 0, Draft(entity, "1").Steps, registry);
        session.Start(42);
        using var stop = new CancellationTokenSource();
        try
        {
            var draft = Draft(entity, "100");
            var pauses = new List<Guid>();
            var trace = new XyrWorkflowTrace(new XyrWorkflowDebugger([draft.Steps[2].Id], (_, entry) =>
            {
                pauses.Add(entry.StepId);
                Assert.Equal(10d, Amount(world, entity));
                session.Step();
                if (cancel && pauses.Count == 3) stop.Cancel();
                return pauses.Count == 1 ? XyrWorkflowDebugCommand.Step : XyrWorkflowDebugCommand.Continue;
            }, stop.Token));
            var run = XyrWorkflowPreview.Prepare(draft, registry, trace, null, null, world);
            if (cancel)
            {
                var error = Record.Exception(() => { run(); });
                if (error is not null) Assert.IsAssignableFrom<OperationCanceledException>(error);
                Assert.Contains(trace.Entries, e => e.Status == XyrWorkflowTraceStatus.Stopped);
            }
            else Assert.Equal(110d, run().Result.Outputs["result"].AsNumber());
            Assert.Equal(draft.Steps.Take(3).Select(s => s.Id), pauses);
            Assert.Equal(3L, session.TickCount);
            Assert.Equal(13d, Amount(session.RunningWorld!, entity));
            Assert.Equal(10d, Amount(world, entity));
            session.Step();
            Assert.Equal(14d, Amount(session.RunningWorld!, entity));
        }
        finally { session.Stop(); }
    }
}