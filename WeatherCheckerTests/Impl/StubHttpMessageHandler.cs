using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace WeatherCheckerTests.Impl;

internal sealed class StubHttpMessageHandler(
    Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
{
    private readonly ConcurrentQueue<HttpRequestMessage> receivedRequests = new();

    public IReadOnlyCollection<HttpRequestMessage> ReceivedRequests => receivedRequests;

    public static StubHttpMessageHandler RespondingWith(
        string content, HttpStatusCode statusCode = HttpStatusCode.OK, string mediaType = "application/json") =>
        new((_, _) => Task.FromResult(new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(content, Encoding.UTF8, mediaType),
        }));

    public static StubHttpMessageHandler Throwing(Exception exception) =>
        new((_, _) => Task.FromException<HttpResponseMessage>(exception));

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        receivedRequests.Enqueue(request);
        return respond(request, cancellationToken);
    }
}
