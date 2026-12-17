using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using Xunit;
using static XuanYu.Simulation.Tests.test_XyrNumericOutputReduction;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYR02S03B03ModelCompilation
{
    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void MultipleOutputsReadOldInputsAndReplaceNumericLocals(int depth)
    {
        var registry = Registry(out var instruction);
        var model = ModelStep(instruction, "x", "y");
        XyrWorkflowStep nested = model;
        for (int i = 0; i < depth; i++)
            nested = new("if", new Dictionary<string, string> { ["condition"] = "true" }, [nested]);
        XyrWorkflowStep[] steps = [Step("set", "x", "input+1"), Step("set", "y", "2"), nested,
            Step("output", "number", "y+1"), Step("output", "flag", "x")];
        var context = Context(3, 0);
        var interpreted = XyrWorkflowCompiler.Compile(steps, registry).Execute(context);
        Assert.Equal(7d, interpreted.Outputs["number"].AsNumber());
        Assert.True(interpreted.Outputs["flag"].AsBoolean());
        foreach (var program in new[] { XyrCompiledWorkflowCompiler.Compile(steps, registry),
                     XyrCompiledWorkflowCompiler.CompilePartitioned(steps, registry) })
        {
            var actual = program.Execute(context);
            Assert.Equal(interpreted.Outputs["number"], actual.Outputs["number"]);
            Assert.Equal(interpreted.Outputs["flag"], actual.Outputs["flag"]);
            var trace = new XyrWorkflowTrace();
            Assert.Equal(actual.Outputs["number"], program.ExecuteTraced(context, trace).Outputs["number"]);
            var entry = Assert.Single(trace.Entries, e => e.StepId == model.Id);
            Assert.Equal(4d, entry.VariablesBefore["x"].AsNumber());
            Assert.Equal(2d, entry.VariablesBefore["y"].AsNumber());
            Assert.Equal(6d, entry.VariablesAfter["y"].AsNumber());
            Assert.True(entry.VariablesAfter["x"].AsBoolean());
        }
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("1/0")]
    [InlineData("true")]
    public void InputErrorsMatchInterpretation(string source)
    {
        var registry = Registry(out var instruction);
        XyrWorkflowStep[] steps = [ModelStep(instruction, source, "2")];
        var context = Context(3, 0);
        var expected = Record.Exception(() => { XyrWorkflowCompiler.Compile(steps, registry).Execute(context); });
        Assert.NotNull(expected);
        foreach (var program in new[] { XyrCompiledWorkflowCompiler.Compile(steps, registry),
                     XyrCompiledWorkflowCompiler.CompilePartitioned(steps, registry) })
        {
            var actual = Record.Exception(() => { program.Execute(context); });
            Assert.NotNull(actual);
            Assert.Equal(expected.GetType(), actual.GetType());
            Assert.Equal(expected.Message, actual.Message);
            if (expected is XylException xyl)
                Assert.Equal(xyl.Position, Assert.IsType<XylException>(actual).Position);
        }
    }

    private static XyrWorkflowRegistry Registry(out XyrWorkflowInstruction instruction)
    {
        var model = XylCompiledMathModel.Compile(XylMathModelJson.Deserialize("""
            {"name":"多输出","inputs":{"a":0,"b":0,"enabled":true},
             "formulas":{"total":"a+b","ok":{"expression":"enabled && a>b","type":"boolean"}},
             "outputs":["total","ok"]}
            """));
        instruction = XyrModelInstruction.Create(Guid.NewGuid(), "多输出", model);
        var registry = XyrWorkflowRegistry.CreateDefault(); registry.Register(instruction); return registry;
    }

    private static XyrWorkflowStep ModelStep(XyrWorkflowInstruction instruction, string a, string b) =>
        new(instruction.Id, new Dictionary<string, string> { ["in.a"] = a, ["in.b"] = b,
            ["in.enabled"] = "true", ["out.total"] = "y", ["out.ok"] = "x" });
}