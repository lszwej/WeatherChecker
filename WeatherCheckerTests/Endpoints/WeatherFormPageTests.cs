using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace WeatherCheckerTests.Endpoints;

[Collection(WebHostCollection.Name)]
public sealed class WeatherFormPageTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Root_ServesFormWithBoundedCoordinateInputs()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("""id="latitude" name="latitude" type="number" """.TrimEnd(), html);
        Assert.Contains("""min="-90" max="90" step="any" required""", html);
        Assert.Contains("""min="-180" max="180" step="any" required""", html);
        Assert.Contains("""id="clear-button" """.TrimEnd(), html);
        Assert.DoesNotContain("value=", html);
    }

    [Theory]
    [InlineData("Warszawa", "52.2297", "21.0122")]
    [InlineData("Kraków", "50.0647", "19.9450")]
    [InlineData("Gdańsk", "54.3520", "18.6466")]
    public async Task Root_ListsCityCoordinateExamplesAboveLatitudeField(string city, string latitude, string longitude)
    {
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync("/");
        var cityExampleIndex = html.IndexOf(
            $"""data-latitude="{latitude}" data-longitude="{longitude}">{city}""", StringComparison.Ordinal);

        Assert.InRange(cityExampleIndex, 0, html.IndexOf("""id="latitude" """.TrimEnd(), StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("/js/weather-form.js", "text/javascript")]
    [InlineData("/css/site.css", "text/css")]
    public async Task StaticAssets_AreServed(string path, string expectedMediaType)
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(expectedMediaType, response.Content.Headers.ContentType?.MediaType);
    }
}
