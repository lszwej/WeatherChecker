using WeatherChecker.Models;

namespace WeatherChecker.Inter;

public interface ILocationSearchService
{
    Task<IReadOnlyList<LocationMatch>> SearchAsync(string name, string language, CancellationToken cancellationToken);
}
