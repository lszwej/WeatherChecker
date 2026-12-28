using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using WeatherChecker.Inter;
using WeatherChecker.Models;
using WeatherCheckerTests.Impl;

namespace WeatherCheckerTests.Endpoints;

[Collection(WebHostCollection.Name)]
public sealed class LocationEndpointsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task SearchLocations_ValidName_ReturnsMatchesFromService()
    {
        var locationSearchService = new FakeLocationSearchService();
        using var client = CreateClient(locationSearchService);

        var matches = await client.GetFromJsonAsync<LocationMatch[]>("/locations?name=%C5%81%C3%B3d%C5%BA");

        Assert.Equal([FakeLocationSearchService.SampleMatch], matches!);
        Assert.Equal("Łódź", Assert.Single(locationSearchService.ReceivedNames));
    }

    [Fact]
    public async Task SearchLocations_NoMatches_ReturnsEmptyArray()
    {
        using var client = CreateClient(new FakeLocationSearchService { Matches = [] });

        Assert.Equal("[]", await client.GetStringAsync("/locations?name=Xqzzy"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("a")]
    [InlineData("%20%20%20")]
    public async Task SearchLocations_BlankOrTooShortName_ReturnsValidationProblem(string name) =>
        await AssertNameIsRejectedAsync(name);

    [Fact]
    public async Task SearchLocations_TooLongName_ReturnsValidationProblem() =>
        await AssertNameIsRejectedAsync(new string('a', 101));

    [Theory]
    [InlineData("", "pl")]
    [InlineData("&language=pl", "pl")]
    [InlineData("&language=en", "en")]
    public async Task SearchLocations_Language_IsPassedToServiceAndDefaultsToPolish(string languageQuery, string expectedLanguage)
    {
        var locationSearchService = new FakeLocationSearchService();
        using var client = CreateClient(locationSearchService);

        await client.GetStringAsync($"/locations?name=Warsaw{languageQuery}");

        Assert.Equal(expectedLanguage, Assert.Single(locationSearchService.ReceivedLanguages));
    }

    [Fact]
    public async Task SearchLocations_UnsupportedLanguage_ReturnsValidationProblem()
    {
        var locationSearchService = new FakeLocationSearchService();
        using var client = CreateClient(locationSearchService);

        var response = await client.GetAsync("/locations?name=Warsaw&language=xx");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(locationSearchService.ReceivedNames);
    }

    [Fact]
    public async Task SearchLocations_MissingName_ReturnsBadRequest()
    {
        using var client = CreateClient(new FakeLocationSearchService());

        var response = await client.GetAsync("/locations");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SearchLocations_ProviderFailure_ReturnsBadGateway()
    {
        using var client = CreateClient(new FakeLocationSearchService
        {
            ExceptionToThrow = new WeatherProviderException("Open-Meteo request failed."),
        });

        var response = await client.GetAsync("/locations?name=Zakopane");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }

    private async Task AssertNameIsRejectedAsync(string name)
    {
        var locationSearchService = new FakeLocationSearchService();
        using var client = CreateClient(locationSearchService);

        var response = await client.GetAsync($"/locations?name={name}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Contains("name", problem!.Errors.Keys);
        Assert.Empty(locationSearchService.ReceivedNames);
    }

    private HttpClient CreateClient(ILocationSearchService locationSearchService) =>
        factory
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(
                services => services.AddSingleton(locationSearchService)))
            .CreateClient();
}
