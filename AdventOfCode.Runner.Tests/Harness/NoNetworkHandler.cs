namespace AdventOfCode.Runner.Tests.Harness;

public sealed class NoNetworkHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        throw new InvalidOperationException($"Test sent an unexpected request to {request.RequestUri}");
}
