using System.Collections.Concurrent;
using WeatherChecker.Inter;
using WeatherChecker.Models;

namespace WeatherCheckerTests.Impl;

internal sealed class FakeLocationSearchService : ILocationSearchService
{
    private readonly ConcurrentQueue<string> receivedNames = new();

    public static readonly LocationMatch SampleMatch = new(
        "Zakopane", "Województwo małopolskie", "Polska", new GeoCoordinates(49.29899, 19.94885));

    public IReadOnlyList<LocationMatch> Matches { get; init; } = [SampleMatch];

    public Exception? ExceptionToThrow { get; init; }

    public IReadOnlyCollection<string> ReceivedNames => receivedNames;

    public Task<IReadOnlyList<LocationMatch>> SearchAsync(string name, CancellationToken cancellationToken)
    {
        receivedNames.Enqueue(name);
        return ExceptionToThrow is null
            ? Task.FromResult(Matches)
            : Task.FromException<IReadOnlyList<LocationMatch>>(ExceptionToThrow);
    }
}
