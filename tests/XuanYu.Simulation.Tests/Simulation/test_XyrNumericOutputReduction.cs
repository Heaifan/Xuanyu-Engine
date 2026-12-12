using System.Linq.Expressions;
using System.Reflection;
using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;
namespace XuanYu.Simulation.Tests;
public sealed class test_XyrNumericOutputReduction
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ActualIndependentOutputAvoidsIntermediateWrapping(bool split)
    {
        var shape = OutputShape(Independent(), split);
        Assert.Equal(1, shape.NumberAt);
        Assert.Equal(100, shape.Finite);
        Assert.Equal(1, shape.NonZero);
        var dynamic = OutputShape([Step("set","x","1"), Step("output","result","(x+input)/100")], split);
        Assert.Equal(0, dynamic.Finite);
        Assert.Equal(2, dynamic.NumberAt);
        var outputOnly = OutputShape([Step("output","result","input+1")], split);
        Assert.Equal((1,0), (outputOnly.NumberAt,outputOnly.Finite));
    }
    [Theory]
    [InlineData("(0+x+x)/0", double.MaxValue)]
    [InlineData("(0+x)/0", 2d)]
    [InlineData("(0+x+missing)/0", 2d)]
    public void OutputKeepsFirstErrorAndPosition(string formula, double input)
    {
        XyrWorkflowStep[] steps = [Step("set","x","input*1"), Step("output","result",formula)];
        var ctx=Context(input,0);
        var reference=XyrWorkflowCompiler.Compile(steps,XyrWorkflowRegistry.CreateDefault());
        var expected=Assert.Throws<XylException>(()=>reference.Execute(ctx));
        foreach(var program in new[]{XyrCompiledWorkflowCompiler.Compile(steps),
                     XyrCompiledWorkflowCompiler.CompilePartitioned(steps)})
        {
            var actual=Assert.Throws<XylException>(()=>program.Execute(ctx));
            Assert.Equal((expected.Message,expected.Position,expected.GetLocation(formula)),
                (actual.Message,actual.Position,actual.GetLocation(formula)));
        }
    }
    [Fact]
    public void OutputKeepsNegativeZeroAndShortCircuit()
    {
        XyrWorkflowStep[] steps=[Step("set","x","-input"),Step("output","result","x/1"),
            Step("output","flag","false && missing>0")];
        foreach(var program in new[]{XyrCompiledWorkflowCompiler.Compile(steps),
                     XyrCompiledWorkflowCompiler.CompilePartitioned(steps)})
        {
            var result=program.Execute(Context(0,0));
            Assert.Equal(long.MinValue,BitConverter.DoubleToInt64Bits(result.Outputs["result"].AsNumber()));
            Assert.False(result.Outputs["flag"].AsBoolean());
        }
    }
    internal static XyrWorkflowStep[] Independent()
    {
        var steps=new List<XyrWorkflowStep>{Step("set","v","input+jitter")};
        for (int i=0;i<100;i++)
            steps.Add(Step("set",$"v{i}",FormattableString.Invariant($"v*0.9990234375+{(i+1)/65536d:G17}")));
        steps.Add(Step("output","result","(0+"+string.Join("+",Enumerable.Range(0,100).Select(i=>$"v{i}"))+")/100"));
        return steps.ToArray();
    }
    internal static XyrWorkflowStep Step(string id,string name,string value)=>
        new(id,new Dictionary<string,string>{["name"]=name,["value"]=value});

    internal static XyrMechanismContext Context(double input,double jitter)
    {
        var bus=new XyrEventBus();
        return new(new("C09",new Dictionary<string,XylValue>{
            ["input"]=XylValue.FromNumber(input), ["jitter"]=XylValue.FromNumber(jitter)}),
            new WorldScene(),1,30,1,new XyrRandomService(42).GetStream("C09"),bus,new XyrEventQueue(bus));
    }
    private static Calls OutputShape(XyrWorkflowStep[] steps,bool split)
    {
        var type=typeof(XyrCompiledWorkflowProgram).Assembly.GetType("XuanYu.Runtime.XyrCompiledWorkflowBuilder")!;
        var builder=Activator.CreateInstance(type,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,
            null,[split],null)!;
        var block=(BlockExpression)type.GetMethod("BuildBlock",BindingFlags.Instance|BindingFlags.NonPublic)!
            .Invoke(builder,[steps,0])!;
        var output=(MethodCallExpression)block.Expressions[^2];
        var result=new Calls();
        result.Visit(output.Arguments[1]);
        return result;
    }
    private sealed class Calls : ExpressionVisitor
    {
        internal int NumberAt,Finite,NonZero;
        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if(node.Method.Name=="NumberAt") NumberAt++;
            if(node.Method.Name=="RequireFiniteNumber") Finite++;
            if(node.Method.Name=="NonZero") NonZero++;
            return base.VisitMethodCall(node);
        }
    }
}
