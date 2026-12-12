using System.Linq.Expressions;
using System.Reflection;
using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed class test_XyrLinearNumericLocals
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnlyLinearNumericAssignmentsBecomeDoubleLocals(bool partition)
    {
        XyrWorkflowStep[] linear = [Set("x","input"), Set("x","x+3"), Set("y","x*2"), Output("a","y")];
        Assert.Equal(new[] { typeof(double), typeof(double) }, Shape(linear, partition).Variables.Select(x => x.Type));
        XyrWorkflowStep branch = new("if", new Dictionary<string, string> { ["condition"]="true" }, linear);
        Assert.Empty(Shape([branch], partition).Variables);
        Assert.Empty(Shape([Set("x", "input"), Output("a", "x")], partition).Variables);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StaticThenDynamicAssignmentsAndTraceRemainEquivalent(bool partition)
    {
        XyrWorkflowStep[] steps = [Set("x","input+1"), Output("b","x"),
            Set("x","false"), Output("a","x"), Set("x","-input"), Output("b","x")];
        var program = Compile(steps, partition);
        var context = Context(XylValue.FromNumber(0d));
        var trace = new XyrWorkflowTrace();
        var expected = program.ExecuteTraced(context, trace);
        var actual = program.Execute(context);
        Assert.Equal(new[] { "b", "a" }, actual.Outputs.Keys.ToArray());
        Assert.Equal(expected.Outputs.ToArray(), actual.Outputs.ToArray());
        Assert.Equal(long.MinValue, BitConverter.DoubleToInt64Bits(actual.Outputs["b"].AsNumber()));
        Assert.False(actual.Outputs["a"].AsBoolean());
        Assert.Equal(steps.Select(x => x.Id), trace.Entries.Select(x => x.StepId));
    }

    [Theory]
    [InlineData("input+missing", true)]
    [InlineData("missing+input", false)]
    [InlineData("(input+input)-input", false)]
    [InlineData("input/0", false)]
    public void NumericErrorsKeepTypeMessageAndSourcePosition(string source, bool useBoolean)
    {
        XyrWorkflowStep[] steps = [Set("x", source), Output("a","x")];
        var context = Context(useBoolean ? XylValue.FromBoolean(false) : XylValue.FromNumber(double.MaxValue));
        var fallback = XyrWorkflowCompiler.Compile(steps, XyrWorkflowRegistry.CreateDefault());
        var error = Assert.Throws<XylException>(() => fallback.Execute(context));
        foreach (bool split in new[] { false, true })
        {
            var result = Assert.Throws<XylException>(() => Compile(steps, split).Execute(context));
            Assert.Equal((error.Message, error.Position, error.GetLocation(source)),
                (result.Message, result.Position, result.GetLocation(source)));
        }
    }

    private static BlockExpression Shape(XyrWorkflowStep[] steps, bool partition)
    {
        var t = typeof(XyrCompiledWorkflowProgram).Assembly.GetType("XuanYu.Runtime.XyrCompiledWorkflowBuilder")!;
        var builder = Activator.CreateInstance(t, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null, [partition], null)!;
        return (BlockExpression)t.GetMethod("BuildBlock", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(builder, [steps, 0])!;
    }

    private static XyrCompiledWorkflowProgram Compile(XyrWorkflowStep[] steps, bool split) =>
        split ? XyrCompiledWorkflowCompiler.CompilePartitioned(steps) : XyrCompiledWorkflowCompiler.Compile(steps);

    private static XyrWorkflowStep Set(string name, string expr) => Step("set", name, expr);
    private static XyrWorkflowStep Output(string name, string expr) => Step("output", name, expr);
    private static XyrWorkflowStep Step(string kind, string name, string expr) =>
        new(kind, new Dictionary<string, string> { ["name"]=name, ["value"]=expr });

    private static XyrMechanismContext Context(XylValue input)
    {
        var bus = new XyrEventBus();
        return new(new("C03-B01", new Dictionary<string,XylValue> { ["input"]=input }),
            new WorldScene(), 1, 30, 1, new XyrRandomService(42).GetStream("C03"), bus, new XyrEventQueue(bus));
    }
}
