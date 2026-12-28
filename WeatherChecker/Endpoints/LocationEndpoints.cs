using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using WeatherChecker.Inter;
using WeatherChecker.Models;

namespace WeatherChecker.Endpoints;

public static class LocationEndpoints
{
    private const int MinNameLength = 2;
    private const int MaxNameLength = 100;

    public static IEndpointRouteBuilder MapLocationEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/locations", SearchLocationsAsync)
            .WithName("SearchLocations")
            .WithTags("Locations")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status502BadGateway);

        return app;
    }

    private static async Task<Ok<IReadOnlyList<LocationMatch>>> SearchLocationsAsync(
        [Required, StringLength(MaxNameLength, MinimumLength = MinNameLength)] string name,
        ILocationSearchService locationSearchService,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await locationSearchService.SearchAsync(name, cancellationToken));
}
