using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL02CR01ACompositionErrors
{
    private readonly Guid _modelId = Guid.NewGuid(), _a = Guid.NewGuid(), _b = Guid.NewGuid();
    private readonly XylCompiledModel _model = XylCompiledModel.Compile(new("基础",
        [new("x", XylValue.FromNumber(1))], [new("y", "x*2")]));

    [Fact]
    public void RejectsSelfCycle() => Reject("循环依赖",
        [Step(_a, new(_a, "y"))]);

    [Fact]
    public void RejectsIndirectCycle() => Reject("循环依赖",
        [Step(_a, new(_b, "y")), Step(_b, new(_a, "y"))]);

    [Fact]
    public void RejectsUnknownStepAndOutput()
    {
        Reject("实例不存在", [Step(_a, new(_b, "y"))]);
        Reject("未定义输出", [Step(_a, new(_b, "missing")), Step(_b, new(null, "input"))]);
    }

    [Fact]
    public void RejectsUnknownInputAndTypeMismatch()
    {
        Reject("未定义复合模型输入", [Step(_a, new(null, "missing"))]);
        Reject("类型不匹配", [Step(_a, new(null, "flag"))]);
    }

    [Fact]
    public void RejectsDuplicateAndUnknownTargetParameters()
    {
        var valid = Step(_a, new(null, "input"));
        Reject("重复连接参数", [valid with { Bindings = [valid.Bindings[0], valid.Bindings[0]] }]);
        Reject("未定义参数", [valid with { Bindings = [new("missing", new(null, "input"))] }]);
        Reject("重复的子模型实例", [valid, valid]);
    }

    [Fact]
    public void RejectsMissingModelAndInvalidPublicOutput()
    {
        var step = Step(_a, new(null, "input"));
        Reject("引用的模型不存在", [step with { ModelId = Guid.NewGuid() }]);
        var error = Assert.Throws<XylModelException>(() => XylCompiledCompositeModel.Compile(
            Definition([step]) with { Outputs = [new("result", new(_a, "missing"))] }, Resolve));
        Assert.Contains("未定义输出", error.Message);
    }

    [Fact]
    public void RejectsInvalidExternalOverrides()
    {
        var compiled = XylCompiledCompositeModel.Compile(Definition([Step(_a, new(null, "input"))]), Resolve);
        Assert.Throws<XylModelException>(() => compiled.Evaluate(new Dictionary<string, XylValue>
            { ["missing"] = XylValue.FromNumber(1) }));
        Assert.Throws<XylModelException>(() => compiled.Evaluate(new Dictionary<string, XylValue>
            { ["input"] = XylValue.FromBoolean(true) }));
    }

    private XylCompositeStep Step(Guid id, XylCompositeSource source) =>
        new(id, _modelId, "节点", [new("x", source)]);

    private IXylExecutableModel? Resolve(Guid id) => id == _modelId ? _model : null;

    private XylCompositeDefinition Definition(XylCompositeStep[] steps) => new("组合",
        [new("input", XylValue.FromNumber(4)), new("flag", XylValue.FromBoolean(true))],
        steps, [new("result", new(_a, "y"))]);

    private void Reject(string message, XylCompositeStep[] steps)
    {
        var error = Assert.Throws<XylModelException>(() => XylCompiledCompositeModel.Compile(Definition(steps), Resolve));
        Assert.Contains(message, error.Message);
    }
}