using System.Net;

namespace Pulsebar.Updates.Tests;

internal sealed class FakeGitHub(HttpStatusCode status, string body) : HttpMessageHandler
{
    public List<HttpRequestMessage> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);

        return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
    }
}
