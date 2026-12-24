using Xunit;
using XuanYu.Editor.UI.Right;

namespace XuanYu.World.Tests;

public sealed class test_TransformNumber
{
    [Theory]
    [InlineData("2.5", 2.5f)]
    [InlineData("-1.25", -1.25f)]
    [InlineData("0", 0f)]
    [InlineData("1e2", 100f)]
    public void TryParse_ValidFloat_ShouldAccept(string text, float expected)
    {
        Assert.True(TransformNumber.TryParse(text, out float value));
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("1,5")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("1e99")]
    public void TryParse_InvalidFloat_ShouldReject(string text)
    {
        Assert.False(TransformNumber.TryParse(text, out _));
    }

    [Theory]
    [InlineData(0f, "0.00")]
    [InlineData(1f, "1.00")]
    [InlineData(1.234f, "1.23")]
    [InlineData(-1.234f, "-1.23")]
    [InlineData(99999.99f, "99999.99")]
    [InlineData(-99999.99f, "-99999.99")]
    public void Display_UsesTwoDecimalsAndSupportsRequestedMagnitude(float value, string expected)
    {
        Assert.Equal(expected, TransformNumber.Display(value));
    }

    [Fact]
    public void Display_NormalizesNegativeZero()
    {
        float negativeZero = BitConverter.Int32BitsToSingle(unchecked((int)0x80000000));
        Assert.Equal("0.00", TransformNumber.Display(negativeZero));
    }

    [Fact]
    public void Edit_PreservesRoundTripPrecision()
    {
        float value = 19.5722836f;
        Assert.True(TransformNumber.TryParse(TransformNumber.Edit(value), out float parsed));
        Assert.Equal(value, parsed);
    }

    [Fact]
    public void Step_ShouldMoveInBothDirections()
    {
        Assert.Equal(2.5f, TransformNumber.Step(2f, 0.1f, 5f));
        Assert.Equal(1.5f, TransformNumber.Step(2f, 0.1f, -5f));
    }

    [Theory]
    [InlineData(25f, 2.5f)]
    [InlineData(-25f, -2.5f)]
    [InlineData(3f, 0f)]
    [InlineData(-3f, 0f)]
    public void Scrub_UsesPointerDeltaAndStep(float pixels, float expected)
    {
        Assert.Equal(expected, TransformNumber.Scrub(0f, 0.5f, pixels));
    }

    [Fact]
    public void Scrub_UsesOriginalValueWithoutAccumulatingError()
    {
        Assert.Equal(2.5f, TransformNumber.Scrub(2f, 0.1f, 25f));
        Assert.Equal(1.5f, TransformNumber.Scrub(2f, 0.1f, -25f));
    }
}