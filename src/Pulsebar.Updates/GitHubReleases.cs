namespace Pulsebar.Updates;

public sealed class GitHubReleases : IReleaseSource, IDisposable
{
    private const int MaximumResponseBytes = 1024 * 1024;

    private static readonly Uri LatestRelease = new("https://api.github.com/repos/RonaldoTirado/PulseBar/releases/latest");
    private static readonly TimeSpan ResponseTimeout = TimeSpan.FromSeconds(30);

    private readonly HttpClient _client;

    public GitHubReleases()
        : this(new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false })
    {
    }

    public GitHubReleases(HttpMessageHandler handler)
    {
        _client = new HttpClient(handler)
        {
            MaxResponseContentBufferSize = MaximumResponseBytes,
            Timeout = ResponseTimeout,
        };
        _client.DefaultRequestHeaders.Add("User-Agent", "PulseBar");
        _client.DefaultRequestHeaders.Add("Accept", "application/vnd.github+json");
        _client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
    }

    public async Task<Release> ReadLatestAsync(CancellationToken stopping)
    {
        return ReleaseReader.Read(await _client.GetByteArrayAsync(LatestRelease, stopping).ConfigureAwait(false));
    }

    public void Dispose()
    {
        _client.Dispose();
    }
}
