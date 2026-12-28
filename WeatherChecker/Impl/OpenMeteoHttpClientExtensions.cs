using System.Text.Json;
using Polly;
using WeatherChecker.Models;

namespace WeatherChecker.Impl;

internal static class OpenMeteoHttpClientExtensions
{
    public static async Task<TResponse> GetFromOpenMeteoAsync<TResponse>(
        this HttpClient httpClient, string requestUri, ILogger logger, CancellationToken cancellationToken)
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
