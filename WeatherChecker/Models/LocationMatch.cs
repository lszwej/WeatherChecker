namespace WeatherChecker.Models;

public sealed record LocationMatch(
    string Name,
    string? Region,
    string? Country,
    GeoCoordinates Coordinates);
