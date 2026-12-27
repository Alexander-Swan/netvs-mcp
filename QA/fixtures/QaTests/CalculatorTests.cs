using QaLib;

namespace QaTests;

// FX-TESTS: 3 passing, 1 failing with a fixed message, 1 skipped. Results are deterministic.
public class CalculatorTests
{
    [Fact]
    public void PassingAdd()
    {
        var sum = Calculator.Add(2, 3); // QA:testLine
        Assert.Equal(5, sum);
    }

    [Fact]
    public void PassingConcat()
    {
        Assert.Equal("ab", Calculator.Concat("a", "b"));
    }

    [Theory]
    [InlineData(0, 0, 0)]
    public void PassingAddTheory(int a, int b, int expected)
    {
        Assert.Equal(expected, Calculator.Add(a, b));
    }

    [Fact]
    public void FailingFixed()
    {
        Assert.True(Calculator.Add(1, 1) == 3, "qa-expected-failure");
    }

    [Fact(Skip = "qa-skip")]
    public void SkippedFixed()
    {
    }
}
