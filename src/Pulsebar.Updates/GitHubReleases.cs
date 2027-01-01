using System.Net;

namespace Pulsebar.Updates;

public sealed class GitHubReleases : IReleaseSource, IInstallerSource, IDisposable
{
    private const int MaximumResponseBytes = 1024 * 1024;
    private const int CopyBufferBytes = 80 * 1024;
    private const string DownloadHostSuffix = ".githubusercontent.com";

    private static readonly Uri LatestRelease = new("https://api.github.com/repos/RonaldoTirado/PulseBar/releases/latest");
    private static readonly Uri Downloads = new("https://github.com/RonaldoTirado/PulseBar/releases/download/");
    private static readonly TimeSpan ResponseTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan DownloadTimeout = TimeSpan.FromHours(1);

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
    }

    public async Task<Release> ReadLatestAsync(CancellationToken stopping)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, LatestRelease);
        request.Headers.Add("Accept", "application/vnd.github+json");
        request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
        using var response = await _client.SendAsync(request, stopping).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        return ReleaseReader.Read(await response.Content.ReadAsByteArrayAsync(stopping).ConfigureAwait(false));
    }

    public async Task DownloadAsync(Release release, Stream destination, CancellationToken stopping)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stopping);
        limit.CancelAfter(DownloadTimeout);
        var file = await FindFileAsync(release, limit.Token).ConfigureAwait(false);
        using var response = await _client
            .GetAsync(file, HttpCompletionOption.ResponseHeadersRead, limit.Token)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStreamAsync(limit.Token).ConfigureAwait(false);

        await using (content.ConfigureAwait(false))
        {
            await CopyAsync(content, destination, release.InstallerBytes, limit.Token).ConfigureAwait(false);
        }
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    private static async Task CopyAsync(Stream content, Stream destination, long expectedBytes, CancellationToken stopping)
    {
        var buffer = new byte[CopyBufferBytes];
        var remaining = expectedBytes;
        int read;

        while ((read = await content.ReadAsync(buffer, stopping).ConfigureAwait(false)) > 0)
        {
            remaining -= read;

            if (remaining < 0)
            {
                throw new InvalidDataException("The installer is larger than announced.");
            }

            await destination.WriteAsync(buffer.AsMemory(0, read), stopping).ConfigureAwait(false);
        }
    }

    private async Task<Uri> FindFileAsync(Release release, CancellationToken stopping)
    {
        var address = new Uri(Downloads, $"v{release.Version}/{release.InstallerName}");
        using var response = await _client
            .GetAsync(address, HttpCompletionOption.ResponseHeadersRead, stopping)
            .ConfigureAwait(false);

        if (response.StatusCode != HttpStatusCode.Found)
        {
            throw new HttpRequestException("GitHub did not say where the installer is.", null, response.StatusCode);
        }

        return response.Headers.Location is { IsAbsoluteUri: true } file && IsDownloadHost(file)
            ? file
            : throw new InvalidDataException("The installer is not in the GitHub download servers.");
    }

    private static bool IsDownloadHost(Uri address)
    {
        return address.Scheme == Uri.UriSchemeHttps
            && address.IsDefaultPort
            && address.Host.EndsWith(DownloadHostSuffix, StringComparison.OrdinalIgnoreCase);
    }
}
