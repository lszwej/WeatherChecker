using WeatherChecker.Models;

namespace WeatherCheckerTests.Models;

public sealed class WeatherConditionTests
{
    [Theory]
    [InlineData(0, "Clear sky")]
    [InlineData(3, "Overcast")]
    [InlineData(51, "Light drizzle")]
    [InlineData(75, "Heavy snowfall")]
    [InlineData(99, "Thunderstorm with heavy hail")]
    public void FromWmoCode_KnownCode_ReturnsMatchingDescription(int code, string expectedDescription)
    {
        var condition = WeatherCondition.FromWmoCode(code);

        Assert.Equal(new WeatherCondition(code, expectedDescription), condition);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(-1)]
    [InlineData(100)]
    public void FromWmoCode_UnknownCode_KeepsCodeWithUnknownDescription(int code)
    {
        var condition = WeatherCondition.FromWmoCode(code);

        Assert.Equal(new WeatherCondition(code, "Unknown"), condition);
    }

    [Fact]
    public void FromWmoCode_MissingCode_ReturnsUnknownCondition()
    {
        var condition = WeatherCondition.FromWmoCode(null);

        Assert.Equal(new WeatherCondition(null, "Unknown"), condition);
    }
}
