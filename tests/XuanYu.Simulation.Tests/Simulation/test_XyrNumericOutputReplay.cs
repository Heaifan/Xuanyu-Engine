using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;
using W=XuanYu.Simulation.Tests.test_XyrNumericOutputReduction;

namespace XuanYu.Simulation.Tests;

public sealed class test_XyrNumericOutputReplay
{
    [Fact]
    public void OriginalIndependentGraphMatchesAllModesAndSeededReplay()
    {
        var steps=W.Independent();
        var registry=XyrWorkflowRegistry.CreateDefault();
        var baseline=XyrWorkflowCompiler.Compile(steps,registry);
        var whole=XyrCompiledWorkflowCompiler.Compile(steps);
        var split=XyrCompiledWorkflowCompiler.CompilePartitioned(steps);
        foreach(double input in new[]{-90d,-0d,0d,2d,3.12d,1e10,1e20,1e150})
        {
            var context=W.Context(input,0.125);
            long bits=Bits(baseline.Execute(context));
            Assert.Equal(bits,Bits(whole.Execute(context)));
            Assert.Equal(bits,Bits(split.Execute(context)));
            Assert.Equal(bits,Bits(split.ExecuteTraced(context,new XyrWorkflowTrace())));
        }
        var hits=new List<Guid>();
        var trace=new XyrWorkflowTrace(new XyrWorkflowDebugger([steps[^1].Id],(_,entry)=>{
            hits.Add(entry.StepId);
            return XyrWorkflowDebugCommand.Continue;
        }));
        Assert.Equal(Replay(steps,null),Replay(steps,trace));
        Assert.Equal(10,hits.Count(id=>id==steps[^1].Id));
        Assert.Equal(10*steps.Length,trace.Entries.Count);
    }

    [Fact]
    public void OutputKeepsNumericOrderAndDynamicReassignment()
    {
        var input=W.Context(1e16,0);
        XyrWorkflowStep[] cancellation=[W.Step("set","x","input*1"), W.Step("output","result","(x+1)-x")];
        XyrWorkflowStep[] dynamic=[W.Step("set","x","input*1"),W.Step("set","x","false"),
            W.Step("set","y","input+1"),W.Step("output","result","x+y")];
        var reference=XyrWorkflowCompiler.Compile(dynamic,XyrWorkflowRegistry.CreateDefault());
        var error=Assert.Throws<XylException>(()=>reference.Execute(input));
        foreach (bool split in new[]{false,true})
        {
            var c=split?XyrCompiledWorkflowCompiler.CompilePartitioned(cancellation)
                :XyrCompiledWorkflowCompiler.Compile(cancellation);
            Assert.Equal(0L,Bits(c.Execute(input)));
            var d=split?XyrCompiledWorkflowCompiler.CompilePartitioned(dynamic)
                :XyrCompiledWorkflowCompiler.Compile(dynamic);
            var actual=Assert.Throws<XylException>(()=>d.Execute(input));
            Assert.Equal((error.Message,error.Position),(actual.Message,actual.Position));
        }
    }

    private static (long Tick,ulong Random,long Bits)[] Replay(XyrWorkflowStep[] steps,XyrWorkflowTrace? trace)
    {
        var session=new SimulationSession(new WorldScene());
        ulong draw=0;
        var seen=new List<(long,ulong,long)>();
        session.RegisterMechanism("独立随机",1,0,ctx=>draw=ctx.Random.NextUInt64());
        session.MechanismExecuted+=x=>seen.Add((x.Tick,draw,Bits(x.Result)));
        var mode=session.RegisterWorkflow(W.Context(3.12,0.125).Definition,1,1,steps,
            XyrWorkflowRegistry.CreateDefault(),trace);
        Assert.Equal(trace is null?XyrWorkflowExecutionMode.Compiled:XyrWorkflowExecutionMode.Traced,mode);
        session.Start(42); session.EnableHistory(12);
        try
        {
            for(int i=0;i<6;i++) session.Step();
            var expected=seen.ToArray();
            Assert.Equal(6,expected.Length);
            session.SetPaused(true);
            Assert.True(session.TryRestoreHistory(2));
            seen.Clear(); session.SetPaused(false);
            for(int i=0;i<4;i++) session.Step();
            Assert.Equal(expected[2..],seen.ToArray());
            return expected;
        }
        finally { session.Stop(); }
    }

    private static long Bits(XyrMechanismResult result) =>
        BitConverter.DoubleToInt64Bits(result.Outputs["result"].AsNumber());
}
