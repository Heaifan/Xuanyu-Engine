using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XyrPrivateLinearSlots
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PreassignmentReadsReserveRealNamesAndErrorsKeepPosition(bool split)
    {
        XyrWorkflowStep[] steps = [Step("set","x","0+x"), Step("set","z","x+3"),
            Step("output","result","z")];
        var program = Compile(steps, split);
        Assert.Equal(new[] { "x" }, Names(program));
        var context = Context(("x",XylValue.FromNumber(2d)), ("X",XylValue.FromNumber(200d)));
        Assert.Equal(5d, Parity(program, steps, context).Outputs["result"].AsNumber());
        ErrorParity(program, steps, Context(("X",XylValue.FromNumber(200d))), "0+x");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TypedThenDynamicAndBackPreservesLocalsAndOldOutput(bool split)
    {
        XyrWorkflowStep[] steps = [Step("set","x","input+1"), Step("output","before","x"),
            Step("set","x","x>0"), Step("output","flag","x"),
            Step("set","x","-input"), Step("output","after","x")];
        var program = Compile(steps, split);
        Assert.Equal(new[] { "input","x" }, Names(program));
        var before = Parity(program, steps, Context(("input",XylValue.FromNumber(0d))));
        _ = Parity(program, steps, Context(("input",XylValue.FromNumber(-8d))));
        Assert.Equal(1d, before.Outputs["before"].AsNumber());
        Assert.True(before.Outputs["flag"].AsBoolean());
        Assert.Equal(long.MinValue, BitConverter.DoubleToInt64Bits(before.Outputs["after"].AsNumber()));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CrossSegmentBranchesKeepLayoutOrderAndPartialInitialization(bool split)
    {
        XyrWorkflowStep nested = Branch("flag", [Step("set","x","input+3")], []);
        for(int i=0;i<8;i++) nested = Branch("flag", [nested], []);
        XyrWorkflowStep[] steps = [nested, Step("output","result","x")];
        var program = Compile(steps, split);
        Assert.Equal(new[] { "flag","x","input" }, Names(program));
        var initialized = Context(("flag",XylValue.FromBoolean(true)),("input",XylValue.FromNumber(2)));
        Assert.Equal(5d, Parity(program, steps, initialized).Outputs["result"].AsNumber());
        ErrorParity(program, steps, Context(("flag",XylValue.FromBoolean(false))), "x");
        var seeded = Context(("flag",XylValue.FromBoolean(false)),("x",XylValue.FromNumber(7)));
        Assert.Equal(7d, Parity(program, steps, seeded).Outputs["result"].AsNumber());
    }

    [Fact]
    public void PackagedAndInterpretedModesKeepUnsupportedInstructionDiagnostic()
    {
        XyrWorkflowStep[] steps = [new("probe_noncompiled",new Dictionary<string,string>())];
        var error=Record.Exception(() => XyrWorkflowCompiler.Compile(steps, XyrWorkflowRegistry.CreateDefault()));
        Assert.NotNull(error);
        Assert.Equal(error.Message, Record.Exception(() => Compile(steps,true))?.Message);
    }

    private static void ErrorParity(XyrCompiledWorkflowProgram program, XyrWorkflowStep[] steps,
        XyrMechanismContext context, string expression)
    {
        var expected=Assert.Throws<XylException>(() => XyrWorkflowCompiler.Compile(steps,XyrWorkflowRegistry.CreateDefault()).Execute(context));
        var actual=Assert.Throws<XylException>(() => program.Execute(context));
        Assert.Equal((expected.Message,expected.Position,expected.GetLocation(expression)),(actual.Message,actual.Position,actual.GetLocation(expression)));
    }

    private static XyrMechanismResult Parity(XyrCompiledWorkflowProgram program, XyrWorkflowStep[] steps, XyrMechanismContext context)
    {
        var trace=new XyrWorkflowTrace();
        var expected=XyrWorkflowCompiler.Compile(steps,XyrWorkflowRegistry.CreateDefault()).Execute(context);
        var traced=program.ExecuteTraced(context,trace);
        var actual=program.Execute(context);
        Assert.Equal(expected.Outputs.Keys, actual.Outputs.Keys);
        Assert.Equal(expected.Outputs.Keys, traced.Outputs.Keys);
        foreach (var (key,value) in expected.Outputs)
        {
            var other=actual.Outputs[key];
            var tracked=traced.Outputs[key];
            Assert.Equal(value.IsBoolean, other.IsBoolean);
            Assert.Equal(value.IsBoolean, tracked.IsBoolean);
            if (value.IsBoolean) { Assert.Equal(value.AsBoolean(),other.AsBoolean()); Assert.Equal(value.AsBoolean(),tracked.AsBoolean()); }
            else
            {
                long bits=BitConverter.DoubleToInt64Bits(value.AsNumber());
                Assert.Equal(bits, BitConverter.DoubleToInt64Bits(other.AsNumber()));
                Assert.Equal(bits, BitConverter.DoubleToInt64Bits(tracked.AsNumber()));
            }
        }
        Assert.NotEmpty(trace.Entries);
        return actual;
    }
}
