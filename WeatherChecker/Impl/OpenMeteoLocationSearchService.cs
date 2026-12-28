using System.Globalization;
using WeatherChecker.Inter;
using WeatherChecker.Models;

namespace WeatherChecker.Impl;

internal sealed class OpenMeteoLocationSearchService(
    HttpClient httpClient, ILogger<OpenMeteoLocationSearchService> logger) : ILocationSearchService
{
    private const string SearchPath = "search";
    private const string ResultLanguage = "pl";
    private const int MaxResults = 10;

    public async Task<IReadOnlyList<LocationMatch>> SearchAsync(string name, CancellationToken cancellationToken)
    {
        var response = await httpClient.GetFromOpenMeteoAsync<OpenMeteoLocationSearchResponse>(
            BuildSearchUri(name), logger, cancellationToken);

        return [.. (response.Results ?? []).SelectMany(MapCompleteResult)];
    }

    private static IEnumerable<LocationMatch> MapCompleteResult(OpenMeteoLocationResult result) =>
        result is { Name: { Length: > 0 } name, Latitude: { } latitude, Longitude: { } longitude }
            ? [new LocationMatch(name, result.Region, result.Country, new GeoCoordinates(latitude, longitude))]
            : [];

    private static string BuildSearchUri(string name) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{SearchPath}?name={Uri.EscapeDataString(name.Trim())}&count={MaxResults}&language={ResultLanguage}&format=json");
}
