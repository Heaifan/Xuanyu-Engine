using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02R01C03B03
{
    [Fact]
    [Trait("Category", "XYRPerformance")]
    public void CompareComplexModel()
    {
        var model = XylCompiledMathModel.Compile(XylMathModelJson.Deserialize("""
            {"name":"性能模型","inputs":{"input":0},
             "formulas":{"a":"input*3+2","b":"a*2-input","result":"b+7"},
             "outputs":["result"]}
            """));
        var program = XyrWorkflowCompiler.Compile([
            Step("set", "a", "input*3+2"), Step("set", "b", "a*2-input"),
            Step("output", "result", "b+7")
        ], XyrWorkflowRegistry.CreateDefault());
        RunComplexCase(new("C-XYL三公式", 10000, 3, 0, 51, 21, program,
            NativeModel, c => c.EvaluateModel(model, c.Inputs)));
    }

    private static XyrMechanismResult NativeModel(XyrMechanismContext context)
    {
        double input = context.Inputs["input"].AsNumber();
        double a = input * 3 + 2;
        double b = a * 2 - input;
        return ComplexResult(b + 7);
    }
}