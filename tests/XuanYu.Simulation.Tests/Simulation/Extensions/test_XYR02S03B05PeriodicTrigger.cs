using XuanYu.Runtime;
using Xunit;
using static XuanYu.Simulation.Tests.test_XyrNumericOutputReduction;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYR02S03B05PeriodicTrigger
{
    private static XyrWorkflowStep Trigger(string period = "1", string order = "0") =>
        new(XyrPeriodicTrigger.InstructionId, new Dictionary<string, string>
            { ["periodTicks"] = period, ["order"] = order });

    private static XyrWorkflowStep Output() => new("output", new Dictionary<string, string>
        { ["name"] = "result", ["value"] = "75" });

    [Fact]
    public void AllCompilersExecuteBodyWithoutTriggerTrace()
    {
        var trigger = Trigger("30", "-2");
        XyrWorkflowStep[] steps = [trigger, Output()];
        Assert.Equal(new XyrPeriodicTrigger(30, -2), XyrPeriodicTrigger.Read(steps));
        var context = Context(3, 0);
        var registry = XyrWorkflowRegistry.CreateDefault();
        var interpreted = XyrWorkflowCompiler.Compile(steps, registry);
        Assert.Equal(75d, interpreted.Execute(context).Outputs["result"].AsNumber());
        foreach (var program in new[] { XyrCompiledWorkflowCompiler.Compile(steps, registry),
                     XyrCompiledWorkflowCompiler.CompilePartitioned(steps, registry) })
        {
            Assert.Equal(75d, program.Execute(context).Outputs["result"].AsNumber());
            var trace = new XyrWorkflowTrace();
            program.ExecuteTraced(context, trace);
            Assert.Equal(steps[1].Id, Assert.Single(trace.Entries).StepId);
        }
    }

    [Theory]
    [InlineData("0", "0")]
    [InlineData("-1", "0")]
    [InlineData("1+1", "0")]
    [InlineData("1", "1.5")]
    public void InvalidArgumentsRejected(string period, string order) =>
        Reject([Trigger(period, order), Output()]);

    [Fact]
    public void InvalidPlacementAndIdentityRejected()
    {
        var trigger = Trigger();
        Reject([Output(), trigger]);
        Reject([trigger, Trigger()]);
        Reject([new("if", new Dictionary<string, string> { ["condition"] = "true" }, [trigger])]);
        Reject([trigger, Output() with { Id = trigger.Id }]);
        Reject([trigger with { Then = [] }]);
    }

    [Fact]
    public void LegacyWorkflowRemainsExecutable()
    {
        XyrWorkflowStep[] steps = [Output()];
        Assert.Null(XyrPeriodicTrigger.Read(steps));
        Assert.Equal(75d, XyrCompiledWorkflowCompiler.Compile(steps)
            .Execute(Context(3, 0)).Outputs["result"].AsNumber());
    }

    private static void Reject(XyrWorkflowStep[] steps)
    {
        Assert.Throws<ArgumentException>(() => XyrWorkflowCompiler.Compile(steps, XyrWorkflowRegistry.CreateDefault()));
        Assert.Throws<ArgumentException>(() => XyrCompiledWorkflowCompiler.Compile(steps));
        Assert.Throws<ArgumentException>(() => XyrCompiledWorkflowCompiler.CompilePartitioned(steps));
    }
}