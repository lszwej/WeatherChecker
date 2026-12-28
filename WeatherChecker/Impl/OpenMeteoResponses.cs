using System.Text.Json.Serialization;

namespace WeatherChecker.Impl;

internal sealed record OpenMeteoCurrentResponse(
    [property: JsonPropertyName("latitude")] double Latitude,
    [property: JsonPropertyName("longitude")] double Longitude,
    [property: JsonPropertyName("timezone")] string? TimeZone,
    [property: JsonPropertyName("utc_offset_seconds")] int UtcOffsetSeconds,
    [property: JsonPropertyName("current")] OpenMeteoCurrentValues? Current);

internal sealed record OpenMeteoCurrentValues(
    [property: JsonPropertyName("time")] DateTime Time,
    [property: JsonPropertyName("temperature_2m")] double? Temperature,
    [property: JsonPropertyName("apparent_temperature")] double? ApparentTemperature,
    [property: JsonPropertyName("relative_humidity_2m")] double? RelativeHumidity,
    [property: JsonPropertyName("wind_speed_10m")] double? WindSpeed,
    [property: JsonPropertyName("weather_code")] int? WeatherCode);

internal sealed record OpenMeteoDailyResponse(
    [property: JsonPropertyName("latitude")] double Latitude,
    [property: JsonPropertyName("longitude")] double Longitude,
    [property: JsonPropertyName("timezone")] string? TimeZone,
    [property: JsonPropertyName("daily")] OpenMeteoDailyValues? Daily);

internal sealed record OpenMeteoDailyValues(
    [property: JsonPropertyName("time")] IReadOnlyList<DateOnly>? Dates,
    [property: JsonPropertyName("weather_code")] IReadOnlyList<int?>? WeatherCodes,
    [property: JsonPropertyName("temperature_2m_min")] IReadOnlyList<double?>? MinTemperatures,
    [property: JsonPropertyName("temperature_2m_max")] IReadOnlyList<double?>? MaxTemperatures,
    [property: JsonPropertyName("precipitation_sum")] IReadOnlyList<double?>? PrecipitationSums,
    [property: JsonPropertyName("wind_speed_10m_max")] IReadOnlyList<double?>? MaxWindSpeeds);

internal sealed record OpenMeteoLocationSearchResponse(
    [property: JsonPropertyName("results")] IReadOnlyList<OpenMeteoLocationResult>? Results);

internal sealed record OpenMeteoLocationResult(
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("latitude")] double? Latitude,
    [property: JsonPropertyName("longitude")] double? Longitude,
    [property: JsonPropertyName("country")] string? Country,
    [property: JsonPropertyName("admin1")] string? Region);

internal sealed record OpenMeteoErrorResponse(
    [property: JsonPropertyName("reason")] string? Reason);
