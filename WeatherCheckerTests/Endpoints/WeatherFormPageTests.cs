using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace WeatherCheckerTests.Endpoints;

[Collection(WebHostCollection.Name)]
public sealed class WeatherFormPageTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string CoordinatesPagePath = "/coordinates.html";

    [Fact]
    public async Task CoordinatesPage_ServesFormWithBoundedCoordinateInputs()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(CoordinatesPagePath);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("""id="latitude" name="latitude" type="number" """.TrimEnd(), html);
        Assert.Contains("""min="-90" max="90" step="any" required""", html);
        Assert.Contains("""min="-180" max="180" step="any" required""", html);
        Assert.Contains("""id="clear-button" """.TrimEnd(), html);
        Assert.DoesNotContain("value=", html);
        Assert.DoesNotContain("id=\"location-name\"", html);
        Assert.Contains("id=\"device-location-button\"", html);
    }

    [Fact]
    public async Task Root_ServesOnlyLocationNameSearch()
    {
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync("/");

        Assert.Contains("id=\"location-name\"", html);
        Assert.Contains("id=\"clear-button\"", html);
        Assert.Contains("id=\"device-location-button\"", html);
        Assert.DoesNotContain("id=\"latitude\"", html);
    }

    [Theory]
    [InlineData("/")]
    [InlineData(CoordinatesPagePath)]
    public async Task Pages_ServeHiddenRecentPlacesBelowForm(string path)
    {
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync(path);
        var recentPlacesIndex = html.IndexOf("""<section id="recent-places" """.TrimEnd(), StringComparison.Ordinal);

        Assert.InRange(recentPlacesIndex, html.IndexOf("</form>", StringComparison.Ordinal), html.Length);
        Assert.Contains("aria-labelledby=\"recent-places-heading\" hidden>", html);
        Assert.Contains("id=\"clear-history-button\"", html);
    }

    [Theory]
    [InlineData("/")]
    [InlineData(CoordinatesPagePath)]
    public async Task Pages_LinkToEachOtherAndMarkCurrentPage(string currentPath)
    {
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync(currentPath);

        Assert.Contains("<a href=\"/\"", html);
        Assert.Contains($"<a href=\"{CoordinatesPagePath}\"", html);
        Assert.Contains($"<a href=\"{currentPath}\" aria-current=\"page\"", html);
    }

    [Theory]
    [InlineData("/")]
    [InlineData(CoordinatesPagePath)]
    public async Task Pages_OfferPolishAndEnglishWithFlags(string path)
    {
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync(path);

        Assert.Contains("""data-language="pl" lang="pl"><img class="flag" src="img/flag-pl.svg" alt="">Polski""", html);
        Assert.Contains("""data-language="en" lang="en"><img class="flag" src="img/flag-gb.svg" alt="">English""", html);
    }

    [Theory]
    [InlineData("Warszawa", "52.2297", "21.0122")]
    [InlineData("Kraków", "50.0647", "19.9450")]
    [InlineData("Gdańsk", "54.3520", "18.6466")]
    public async Task CoordinatesPage_ListsCityCoordinateExamplesAboveLatitudeField(string city, string latitude, string longitude)
    {
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync(CoordinatesPagePath);
        var cityExampleIndex = html.IndexOf(
            $"""data-latitude="{latitude}" data-longitude="{longitude}">{city}""", StringComparison.Ordinal);

        Assert.InRange(cityExampleIndex, 0, html.IndexOf("""id="latitude" """.TrimEnd(), StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("/js/location-search.js")]
    [InlineData("/js/coordinates-form.js")]
    public async Task PageScripts_UseDeviceLocationAndHistory(string scriptPath)
    {
        using var client = factory.CreateClient();

        var script = await client.GetStringAsync(scriptPath);

        Assert.Contains("./device-lookup.js", script);
        Assert.Contains("./recent-places.js", script);
    }

    [Theory]
    [InlineData("/js/coordinates-form.js", "text/javascript")]
    [InlineData("/js/location-search.js", "text/javascript")]
    [InlineData("/js/device-location.js", "text/javascript")]
    [InlineData("/js/device-lookup.js", "text/javascript")]
    [InlineData("/js/device-place.js", "text/javascript")]
    [InlineData("/js/location-memory.js", "text/javascript")]
    [InlineData("/js/place-text.js", "text/javascript")]
    [InlineData("/js/recent-places.js", "text/javascript")]
    [InlineData("/js/weather-lookup.js", "text/javascript")]
    [InlineData("/js/api-client.js", "text/javascript")]
    [InlineData("/js/i18n.js", "text/javascript")]
    [InlineData("/js/translations.js", "text/javascript")]
    [InlineData("/js/language-menu.js", "text/javascript")]
    [InlineData("/img/flag-pl.svg", "image/svg+xml")]
    [InlineData("/img/flag-gb.svg", "image/svg+xml")]
    [InlineData("/css/site.css", "text/css")]
    public async Task StaticAssets_AreServed(string path, string expectedMediaType)
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(expectedMediaType, response.Content.Headers.ContentType?.MediaType);
    }
}
