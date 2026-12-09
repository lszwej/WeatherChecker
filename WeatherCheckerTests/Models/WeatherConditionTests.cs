using WeatherChecker.Models;

namespace WeatherCheckerTests.Models;

public sealed class WeatherConditionTests
{
    [Theory]
    [InlineData(0, "Bezchmurnie")]
    [InlineData(3, "Zachmurzenie całkowite")]
    [InlineData(51, "Słaba mżawka")]
    [InlineData(75, "Intensywne opady śniegu")]
    [InlineData(99, "Burza z silnym gradem")]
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

        Assert.Equal(new WeatherCondition(code, "Nieznane"), condition);
    }

    [Fact]
    public void FromWmoCode_MissingCode_ReturnsUnknownCondition()
    {
        var condition = WeatherCondition.FromWmoCode(null);

        Assert.Equal(new WeatherCondition(null, "Nieznane"), condition);
    }
}
