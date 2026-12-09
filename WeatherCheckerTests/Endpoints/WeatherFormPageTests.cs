using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace WeatherCheckerTests.Endpoints;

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
        Assert.Contains("""type="reset" """.TrimEnd(), html);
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
