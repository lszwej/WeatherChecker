using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace WeatherCheckerTests.Endpoints;

[Collection(WebHostCollection.Name)]
public sealed class HttpsSupportTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string HttpsPort = "7050";
    private const string StrictTransportSecurityHeader = "Strict-Transport-Security";

    [Theory]
    [InlineData("/")]
    [InlineData("/coordinates.html")]
    [InlineData("/weather/current?latitude=50.03&longitude=19.56")]
    public async Task HttpRequest_IsRedirectedToSameAddressOverHttps(string pathAndQuery)
    {
        using var client = CreateClient(Environments.Development, "http://weather.example");

        using var response = await client.GetAsync(pathAndQuery);

        Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
        Assert.Equal(
            new Uri($"https://weather.example:{HttpsPort}{pathAndQuery}"),
            response.Headers.Location);
    }

    [Theory]
    [InlineData("Development", false)]
    [InlineData("Production", true)]
    public async Task HttpsResponse_RequiresStrictTransportSecurityOnlyOutsideDevelopment(
        string environment, bool isHeaderExpected)
    {
        using var client = CreateClient(environment, "https://weather.example");

        using var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(isHeaderExpected, response.Headers.Contains(StrictTransportSecurityHeader));
    }

    private HttpClient CreateClient(string environment, string baseAddress) =>
        factory
            .WithWebHostBuilder(host => host
                .UseEnvironment(environment)
                .UseSetting("https_port", HttpsPort))
            .CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri(baseAddress),
                AllowAutoRedirect = false,
            });
}
