using System.Net;

namespace AdventOfCode.Runner.Tests.Harness;

public sealed class RecordingAocHandler(Func<HttpResponseMessage> reply) : HttpMessageHandler
{
    private readonly List<RecordedRequest> requests = [];

    public IReadOnlyList<RecordedRequest> Requests => this.requests;

    public static RecordingAocHandler Page(string html) =>
        new(() => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(html) });

    public static RecordingAocHandler Status(HttpStatusCode status) =>
        new(() => new HttpResponseMessage(status) { Content = new StringContent(string.Empty) });

    public static RecordingAocHandler Redirect(string location) =>
        new(() => new HttpResponseMessage(HttpStatusCode.Found) { Headers = { Location = new Uri(location, UriKind.Relative) } });

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        this.requests.Add(new RecordedRequest(
            request.Method,
            request.RequestUri!,
            request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken),
            request.Content?.Headers.ContentType?.MediaType ?? string.Empty,
            request.Headers.TryGetValues("Cookie", out var cookies) ? string.Join("; ", cookies) : string.Empty,
            request.Headers.UserAgent.ToString()));
        return reply();
    }
}

public sealed record RecordedRequest(
    HttpMethod Method, Uri Uri, string Body, string ContentType, string Cookie, string UserAgent);
