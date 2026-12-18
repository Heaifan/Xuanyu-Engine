using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYR02R01C01Definition
{
    [Fact]
    public void Registry_ExposesInstructionMetadata()
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        Assert.Equal(new[] { "event.cancel", "event.publish", "event.schedule", "if", "math.abs",
            "output", "set", "time.delta", "time.now", "trigger.event", "trigger.periodic" },
            registry.Instructions.Select(i => i.Id).OrderBy(id => id, StringComparer.Ordinal));
        Assert.Equal(7, registry.Instructions.Count(i => i.Category == XyrTimeEventInstructions.Category));
        Assert.True(registry.Get("if").HasBranches);
        Assert.Equal(XyrWorkflowParameterKind.Expression, Assert.Single(registry.Get("if").Parameters).Kind);
        Assert.False(registry.Get("set").HasBranches);
        Assert.Throws<ArgumentException>(() => registry.Register(registry.Get("set")));
    }

    [Fact]
    public void Compiler_RejectsUnknownInstruction()
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        Assert.Throws<ArgumentException>(() => XyrWorkflowCompiler.Compile(
            [new("unknown", new Dictionary<string, string>())], registry));
    }

    [Fact]
    public void Compiler_RejectsMissingUnexpectedAndBlankArguments()
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        foreach (var args in new Dictionary<string, string>[]
        {
            new() { ["name"] = "x" },
            new() { ["name"] = "x", ["wrong"] = "1" },
            new() { ["name"] = "x", ["value"] = "1", ["extra"] = "2" },
            new() { ["name"] = " ", ["value"] = "1" }
        })
            Assert.Throws<ArgumentException>(() => XyrWorkflowCompiler.Compile([new("set", args)], registry));
    }

    [Fact]
    public void Compiler_RejectsBranchesOnOrdinaryInstructions()
    {
        var step = new XyrWorkflowStep("set", new Dictionary<string, string>
            { ["name"] = "x", ["value"] = "1" }, []);
        Assert.Throws<ArgumentException>(() => XyrWorkflowCompiler.Compile(
            [step], XyrWorkflowRegistry.CreateDefault()));
    }

    [Fact]
    public void Compiler_RejectsDuplicateAndEmptyStepIds()
    {
        var step = new XyrWorkflowStep("output", new Dictionary<string, string>
            { ["name"] = "x", ["value"] = "1" });
        var registry = XyrWorkflowRegistry.CreateDefault();
        Assert.Throws<ArgumentException>(() => XyrWorkflowCompiler.Compile([step, step], registry));
        Assert.Throws<ArgumentException>(() => XyrWorkflowCompiler.Compile(
            [step with { Id = Guid.Empty }], registry));
    }
}