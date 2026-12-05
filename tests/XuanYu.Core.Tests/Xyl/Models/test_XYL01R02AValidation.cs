using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL01R02AValidation
{
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("2x")]
    [InlineData("a-b")]
    [InlineData(" x")]
    [InlineData("pi")]
    [InlineData("π")]
    [InlineData("e")]
    [InlineData("true")]
    [InlineData("false")]
    public void InvalidOrReservedNames(string name)
    {
        Assert.Throws<XylModelException>(() => XylCompiledModel.Compile(new("模型",
            [new(name, XylValue.FromNumber(1))], [new("result", "1")])));
    }

    [Fact]
    public void InvalidOutputName()
    {
        Assert.Throws<XylModelException>(() => XylCompiledModel.Compile(new("模型", [], [new("a+b", "1")])));
    }

    [Fact]
    public void DuplicateParameter()
    {
        var p = new XylModelParameter("x", XylValue.FromNumber(1));
        Assert.Throws<XylModelException>(() => XylCompiledModel.Compile(new("模型", [p, p], [new("y", "x")])));
    }

    [Fact]
    public void DuplicateOutput()
    {
        Assert.Throws<XylModelException>(() => XylCompiledModel.Compile(new("模型", [],
            [new("y", "1"), new("y", "2")])));
    }

    [Fact]
    public void InputOutputNameConflict()
    {
        Assert.Throws<XylModelException>(() => XylCompiledModel.Compile(new("模型",
            [new("x", XylValue.FromNumber(1))], [new("x", "x+1")])));
    }

    [Fact]
    public void EmptyModelName()
    {
        Assert.Throws<XylModelException>(() => XylCompiledModel.Compile(new("", [], [new("y", "1")])));
    }

    [Fact]
    public void NoOutputs()
    {
        Assert.Throws<XylModelException>(() => XylCompiledModel.Compile(new("模型", [], [])));
    }

    [Fact]
    public void EmptyExpression()
    {
        var error = Assert.Throws<XylModelException>(() => XylCompiledModel.Compile(new("模型", [], [new("y", " ")])));
        Assert.Equal("y", error.OutputName);
    }

    [Fact]
    public void SyntaxErrorPreservesOutputAndPosition()
    {
        var error = Assert.Throws<XylModelException>(() => XylCompiledModel.Compile(new("模型", [], [new("y", "1 + @")])));
        Assert.Equal("y", error.OutputName);
        Assert.Equal(4, Assert.IsType<XylException>(error.FormulaError).Position);
    }

    [Fact]
    public void CaseSensitiveNames()
    {
        var model = XylCompiledModel.Compile(new("模型",
            [new("x", XylValue.FromNumber(1)), new("X", XylValue.FromNumber(2))], [new("y", "x+X")]));
        Assert.Equal(3d, model.Evaluate()["y"].AsNumber());
    }
}