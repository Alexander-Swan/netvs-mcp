using Xunit;

public class FixtureTests
{
    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 4)]
    public void ParameterizedPassingCase(int value, int expected) => Assert.Equal(expected, value * 2);

    [Fact]
    public void PassingCase() => Assert.Equal("fixture", Identity("fixture"));

    [Fact]
    [Trait("Category", "IntentionalFailure")]
    public void IntentionalFailure() => Assert.Equal("expected", Identity("actual")); // FAILURE_LOCATION

    private static string Identity(string value) => value;
}
