using System.Globalization;
using System.Text.Json;
using Polly;
using WeatherChecker.Inter;
using WeatherChecker.Models;

namespace WeatherChecker.Impl;

internal sealed class OpenMeteoWeatherService(HttpClient httpClient, ILogger<OpenMeteoWeatherService> logger)
    : IWeatherService
{
    private const string ForecastPath = "forecast";
    private const string CurrentVariables =
        "temperature_2m,apparent_temperature,relative_humidity_2m,wind_speed_10m,weather_code";
    private const string DailyVariables =
        "weather_code,temperature_2m_min,temperature_2m_max,precipitation_sum,wind_speed_10m_max";

    public async Task<CurrentWeather> GetCurrentWeatherAsync(GeoCoordinates location, CancellationToken cancellationToken)
    {
        var requestUri = BuildForecastUri(location, $"current={CurrentVariables}");
        var response = await GetFromOpenMeteoAsync<OpenMeteoCurrentResponse>(requestUri, cancellationToken);

        var current = response.Current
            ?? throw new WeatherProviderException("Open-Meteo response is missing current weather data.");

        var currentWeather = new CurrentWeather(
            Location: new GeoCoordinates(response.Latitude, response.Longitude),
            TimeZone: response.TimeZone ?? "GMT",
            ObservedAt: new DateTimeOffset(current.Time, TimeSpan.FromSeconds(response.UtcOffsetSeconds)),
            TemperatureCelsius: current.Temperature,
            ApparentTemperatureCelsius: current.ApparentTemperature,
            RelativeHumidityPercent: current.RelativeHumidity,
            WindSpeedKmh: current.WindSpeed,
            Condition: WeatherCondition.FromWmoCode(current.WeatherCode));

        logger.LogInformation("Current weather lookup performed");
        return currentWeather;
    }

    public async Task<WeatherForecast> GetDailyForecastAsync(
        GeoCoordinates location, int days, CancellationToken cancellationToken)
    {
        var requestUri = BuildForecastUri(
            location, string.Create(CultureInfo.InvariantCulture, $"daily={DailyVariables}&forecast_days={days}"));
        var response = await GetFromOpenMeteoAsync<OpenMeteoDailyResponse>(requestUri, cancellationToken);

        var forecast = new WeatherForecast(
            Location: new GeoCoordinates(response.Latitude, response.Longitude),
            TimeZone: response.TimeZone ?? "GMT",
            Days: MapDailyForecasts(response.Daily));

        logger.LogInformation("Daily forecast lookup performed");
        return forecast;
    }

    private static IReadOnlyList<DailyForecast> MapDailyForecasts(OpenMeteoDailyValues? daily)
    {
        if (daily is not
            {
                Dates: { } dates,
                WeatherCodes: { } codes,
                MinTemperatures: { } minTemperatures,
                MaxTemperatures: { } maxTemperatures,
                PrecipitationSums: { } precipitationSums,
                MaxWindSpeeds: { } maxWindSpeeds,
            }
            || new[] { codes.Count, minTemperatures.Count, maxTemperatures.Count, precipitationSums.Count, maxWindSpeeds.Count }
                .Any(count => count != dates.Count))
        {
            throw new WeatherProviderException("Open-Meteo returned incomplete daily forecast data.");
        }

        return
        [
            .. dates.Select((date, dayIndex) => new DailyForecast(
                Date: date,
                MinTemperatureCelsius: minTemperatures[dayIndex],
                MaxTemperatureCelsius: maxTemperatures[dayIndex],
                PrecipitationSumMm: precipitationSums[dayIndex],
                MaxWindSpeedKmh: maxWindSpeeds[dayIndex],
                Condition: WeatherCondition.FromWmoCode(codes[dayIndex])))
        ];
    }

    private static string BuildForecastUri(GeoCoordinates location, string variablesQuery) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{ForecastPath}?latitude={location.Latitude}&longitude={location.Longitude}&{variablesQuery}&timezone=auto");

    private async Task<TResponse> GetFromOpenMeteoAsync<TResponse>(string requestUri, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync(requestUri, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var reason = await TryReadErrorReasonAsync(response, cancellationToken);
                throw new WeatherProviderException(
                    $"Open-Meteo responded with {(int)response.StatusCode}: {reason ?? response.ReasonPhrase}.");
            }

            return await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken)
                ?? throw new WeatherProviderException("Open-Meteo returned an empty response.");
        }
        catch (Exception exception) when (IsProviderFailure(exception, cancellationToken))
        {
            logger.LogWarning(exception, "Request to Open-Meteo failed: {RequestUri}", requestUri);
            throw new WeatherProviderException("Open-Meteo request failed.", exception);
        }
    }

    private static bool IsProviderFailure(Exception exception, CancellationToken cancellationToken) =>
        exception switch
        {
            HttpRequestException or JsonException or ExecutionRejectedException => true,
            OperationCanceledException => !cancellationToken.IsCancellationRequested,
            _ => false,
        };

    private static async Task<string?> TryReadErrorReasonAsync(
        HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var error = await response.Content.ReadFromJsonAsync<OpenMeteoErrorResponse>(cancellationToken);
            return error?.Reason;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
