namespace WeatherChecker.Models;

public sealed record CurrentWeather(
    GeoCoordinates Location,
    string TimeZone,
    DateTimeOffset ObservedAt,
    double? TemperatureCelsius,
    double? ApparentTemperatureCelsius,
    double? RelativeHumidityPercent,
    double? WindSpeedKmh,
    WeatherCondition Condition);
