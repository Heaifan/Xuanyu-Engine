using System.Linq.Expressions;
using System.Reflection;
using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed class test_XyrNativeLocalBoundary
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LongPrefixDoesNotRequireSlotsForPrivateVariables(bool split)
    {
        var steps = Enumerable.Range(0, 100).Select(i => Step("set", $"t{i}", i == 0 ? "input+0.125" : $"t{i-1}+0.125"))
            .Append(Step("math.abs", "answer", "t99"))
            .Append(Step("output", "result", "answer")).ToArray();
        var registry = XyrWorkflowRegistry.CreateDefault();
        var program = Build(steps, registry, split);
        var layout = (XyrVariableSlotLayout)typeof(XyrCompiledWorkflowProgram)
            .GetField("_layout", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(program)!;
        foreach (double input in new[] { -20d, 8d, -0d, double.Epsilon })
        {
            var context = test_XyrNumericOutputReduction.Context(input, 0);
            var reference = XyrWorkflowCompiler.Compile(steps, registry).Execute(context).Outputs["result"];
            Assert.Equal(Bits(reference), Bits(program.Execute(context).Outputs["result"]));
        }
        Assert.Equal(3, layout.Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OpaqueEmitterCanReadAndConditionallyOverwriteTypedLocal(bool split)
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        registry.Register(new("maybe", "条件动态写入", "测试", [], false, (frame, _) =>
        {
            if (XylExpression.Parse("input>0").Evaluate(frame.Variables).AsBoolean())
                frame.SetVariable("x", XylValue.FromBoolean(true));
        })
        {
            Compile = (_, c) =>
            {
                var write = c.SetVariable("x", Expression.Constant(XylValue.FromBoolean(true)));
                var test = Expression.Call(c.Evaluate("input>0"), nameof(XylValue.AsBoolean), null);
                return Expression.IfThen(test, write);
            }
        });
        XyrWorkflowStep[] steps = [Step("set", "x", "-0"), Step("set", "stay", "3"),
            new("maybe", new Dictionary<string, string>()), Step("output", "x", "x"), Step("output", "stay", "stay")];
        var oracle = XyrWorkflowCompiler.Compile(steps, registry);
        var actual = Build(steps, registry, split);
        var before = actual.Execute(test_XyrNumericOutputReduction.Context(-1, 0));
        foreach (int value in new[] { -1, 1 })
        {
            var ctx = test_XyrNumericOutputReduction.Context(value, 0);
            Assert.Equal(oracle.Execute(ctx).Outputs.ToArray(), actual.Execute(ctx).Outputs.ToArray());
            Assert.Equal(oracle.Execute(ctx).Outputs.ToArray(), actual.ExecuteTraced(ctx, new()).Outputs.ToArray());
        }
        Assert.Equal(long.MinValue, Bits(before.Outputs["x"]));
    }

    [Fact]
    public void SelfWriteReadsPreviousLocalAndLaterExpressionReadsNewValue()
    {
        XyrWorkflowStep[] steps = [Step("set", "x", "-input"), Step("math.abs", "x", "x"),
            Step("set", "next", "x+1"), Step("output", "result", "next")];
        var actual = Build(steps, XyrWorkflowRegistry.CreateDefault(), true);
        Assert.Equal(8d, actual.Execute(test_XyrNumericOutputReduction.Context(7, 0)).Outputs["result"].AsNumber());
    }

    private static long Bits(XylValue value) => BitConverter.DoubleToInt64Bits(value.AsNumber());
    private static XyrWorkflowStep Step(string id, string name, string value) =>
        new(id, new Dictionary<string, string> { ["name"] = name, ["value"] = value });
    private static XyrCompiledWorkflowProgram Build(XyrWorkflowStep[] steps, XyrWorkflowRegistry registry, bool split) =>
        split ? XyrCompiledWorkflowCompiler.CompilePartitioned(steps, registry) : XyrCompiledWorkflowCompiler.Compile(steps, registry);
}
