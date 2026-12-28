using System.ComponentModel.DataAnnotations;

namespace WeatherChecker.Configuration;

public sealed class OpenMeteoOptions
{
    public const string SectionName = "OpenMeteo";

    [Required]
    public required Uri BaseUrl { get; init; }

    [Required]
    public required Uri GeocodingBaseUrl { get; init; }
}
