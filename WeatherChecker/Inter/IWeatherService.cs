using WeatherChecker.Models;

namespace WeatherChecker.Inter;

public interface IWeatherService
{
    Task<CurrentWeather> GetCurrentWeatherAsync(GeoCoordinates location, CancellationToken cancellationToken);

    Task<WeatherForecast> GetDailyForecastAsync(GeoCoordinates location, int days, CancellationToken cancellationToken);
}
