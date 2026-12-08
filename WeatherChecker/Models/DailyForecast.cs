namespace WeatherChecker.Models;

public sealed record DailyForecast(
    DateOnly Date,
    double? MinTemperatureCelsius,
    double? MaxTemperatureCelsius,
    double? PrecipitationSumMm,
    double? MaxWindSpeedKmh,
    WeatherCondition Condition);

public sealed record WeatherForecast(
    GeoCoordinates Location,
    string TimeZone,
    IReadOnlyList<DailyForecast> Days);
