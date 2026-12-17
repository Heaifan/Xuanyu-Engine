using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02S03B03Performance
{
    [Fact]
    [Trait("Category", "XYRPerformance")]
    public void PureNumericBaseline()
    {
        Pure("D-短链", [Step("set", "x", "input+1"), Step("math.abs", "x", "x"), Step("output", "result", "x*2")]);
        Pure("D-百变量归约", test_XyrNumericOutputReduction.Independent());
    }

    private void Pure(string workload, XyrWorkflowStep[] steps)
    {
        var context = test_XyrNumericOutputReduction.Context(8, .25);
        var reference = XyrWorkflowCompiler.Compile(steps, XyrWorkflowRegistry.CreateDefault());
        double expected = reference.Execute(context).Outputs["result"].AsNumber();
        Mode Bind(string name, XyrCompiledWorkflowProgram program) =>
            new(name, () => program.Execute(context).Outputs["result"].AsNumber(), () => { });
        var modes = new[] { Bind("整体-A", XyrCompiledWorkflowCompiler.Compile(steps)),
            Bind("整体-A/A", XyrCompiledWorkflowCompiler.Compile(steps)),
            Bind("分段", XyrCompiledWorkflowCompiler.CompilePartitioned(steps)) };
        foreach (var mode in modes) Assert.Equal(expected, mode.Run());
        Compare(workload, modes, 256, 4096, count =>
        {
            double sum = 0;
            for (int i = 0; i < count; i++) sum += expected;
            return sum;
        });
    }
}