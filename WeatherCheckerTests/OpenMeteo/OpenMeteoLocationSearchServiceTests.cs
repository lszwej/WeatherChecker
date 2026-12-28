using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using WeatherChecker.Impl;
using WeatherChecker.Models;
using WeatherCheckerTests.Impl;

namespace WeatherCheckerTests.OpenMeteo;

public sealed class OpenMeteoLocationSearchServiceTests
{
    [Fact]
    public async Task SearchAsync_ValidResponse_MapsMatchesInProviderOrder()
    {
        const string json = """
            {
              "results": [
                { "name": "Łódź", "latitude": 51.77058, "longitude": 19.47395, "country": "Polska", "admin1": "Województwo łódzkie" },
                { "name": "Łódź", "latitude": 52.2545, "longitude": 16.74231 }
              ]
            }
            """;
        var service = CreateService(StubHttpMessageHandler.RespondingWith(json));

        var matches = await service.SearchAsync("Łódź", "pl", CancellationToken.None);

        Assert.Equal(
            [
                new LocationMatch("Łódź", "Województwo łódzkie", "Polska", new GeoCoordinates(51.77058, 19.47395)),
                new LocationMatch("Łódź", null, null, new GeoCoordinates(52.2545, 16.74231)),
            ],
            matches);
    }

    [Theory]
    [InlineData("""{ "generationtime_ms": 0.1 }""")]
    [InlineData("""{ "results": [] }""")]
    [InlineData("""{ "results": [{ "name": "Łódź", "latitude": 51.77 }, { "latitude": 1, "longitude": 2 }] }""")]
    public async Task SearchAsync_NoCompleteResults_ReturnsEmptyList(string json)
    {
        var service = CreateService(StubHttpMessageHandler.RespondingWith(json));

        Assert.Empty(await service.SearchAsync("Łódź", "pl", CancellationToken.None));
    }

    [Fact]
    public async Task SearchAsync_NameWithSpecialCharacters_SendsTrimmedEscapedName()
    {
        var handler = StubHttpMessageHandler.RespondingWith("{}");

        await CreateService(handler).SearchAsync("  Łódź&count=99 ", "pl", CancellationToken.None);

        var requestUri = Assert.Single(handler.ReceivedRequests).RequestUri!;
        Assert.Equal("/v1/search", requestUri.AbsolutePath);
        Assert.Equal("?name=%C5%81%C3%B3d%C5%BA%26count%3D99&count=10&language=pl&format=json", requestUri.Query);
    }

    [Theory]
    [InlineData("pl")]
    [InlineData("en")]
    public async Task SearchAsync_Language_IsSentToProvider(string language)
    {
        var handler = StubHttpMessageHandler.RespondingWith("{}");

        await CreateService(handler).SearchAsync("Warsaw", language, CancellationToken.None);

        Assert.Contains($"&language={language}&", Assert.Single(handler.ReceivedRequests).RequestUri!.Query);
    }

    [Fact]
    public async Task SearchAsync_ErrorResponse_ThrowsWeatherProviderException()
    {
        var service = CreateService(StubHttpMessageHandler.RespondingWith("{}", HttpStatusCode.ServiceUnavailable));

        var exception = await Assert.ThrowsAsync<WeatherProviderException>(
            () => service.SearchAsync("Łódź", "pl", CancellationToken.None));

        Assert.Contains("503", exception.Message);
    }

    private static OpenMeteoLocationSearchService CreateService(StubHttpMessageHandler handler) =>
        new(
            new HttpClient(handler) { BaseAddress = new Uri("https://geocoding-api.open-meteo.com/v1/") },
            NullLogger<OpenMeteoLocationSearchService>.Instance);
}
