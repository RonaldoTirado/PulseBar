using System.Net;

namespace Pulsebar.Updates.Tests;

public class GitHubDownloadTests
{
    private const string Address = "https://github.com/RonaldoTirado/PulseBar/releases/download/v1.14.0/pulsebar-setup-1.14.0.exe";
    private const string FileAddress = "https://release-assets.githubusercontent.com/file?signature=1";

    private static readonly byte[] Content = [.. Enumerable.Range(0, 200_000).Select(value => (byte)value)];
    private static readonly Release Release = new(new Version(1, 14, 0), Content.Length, new string('a', 64));

    [Fact]
    public async Task TheInstallerComesFromTheFixedAddress()
    {
        using var gitHub = CreateGitHub(FileAddress);

        Assert.Equal(Content, await DownloadAsync(gitHub));
        Assert.Equal([Address, FileAddress], gitHub.Requests.Select(request => request.RequestUri!.AbsoluteUri));
        Assert.All(gitHub.Requests, request =>
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Null(request.Content);
            Assert.Equal(["User-Agent"], request.Headers.Select(header => header.Key));
            Assert.Equal("PulseBar", request.Headers.UserAgent.ToString());
        });
    }

    [Theory]
    [InlineData("http://release-assets.githubusercontent.com/file")]
    [InlineData("https://release-assets.githubusercontent.com:8443/file")]
    [InlineData("https://githubusercontent.com.example.com/file")]
    [InlineData("https://examplegithubusercontent.com/file")]
    [InlineData("https://example.com/.githubusercontent.com")]
    [InlineData("https://release-assets.githubusercontent.com@example.com/file")]
    [InlineData("file:///C:/file.exe")]
    [InlineData("/file")]
    [InlineData(null)]
    public async Task AnotherServerIsNeverAsked(string? location)
    {
        using var gitHub = CreateGitHub(location);

        await Assert.ThrowsAsync<InvalidDataException>(() => DownloadAsync(gitHub));
        Assert.Single(gitHub.Requests);
    }

    [Fact]
    public async Task ASecondRedirectionIsRejected()
    {
        using var gitHub = new FakeGitHub(_ => CreateRedirection(FileAddress));

        await Assert.ThrowsAsync<HttpRequestException>(() => DownloadAsync(gitHub));
        Assert.Equal(2, gitHub.Requests.Count);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task AnUnexpectedStatusIsRejected(HttpStatusCode status)
    {
        using var gitHub = new FakeGitHub(status, "body");

        var failure = await Assert.ThrowsAsync<HttpRequestException>(() => DownloadAsync(gitHub));

        Assert.Equal(status, failure.StatusCode);
    }

    [Fact]
    public async Task NothingBeyondTheAnnouncedSizeIsWritten()
    {
        using var gitHub = CreateGitHub(FileAddress);
        using var releases = new GitHubReleases(gitHub);
        using var destination = new MemoryStream();
        var smaller = Release with { InstallerBytes = Content.Length - 1 };

        await Assert.ThrowsAsync<InvalidDataException>(
            () => releases.DownloadAsync(smaller, destination, TestContext.Current.CancellationToken));

        Assert.True(destination.Length <= smaller.InstallerBytes);
    }

    private static FakeGitHub CreateGitHub(string? location)
    {
        return new FakeGitHub(request => request.RequestUri!.Host == "github.com"
            ? CreateRedirection(location)
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Content) });
    }

    private static HttpResponseMessage CreateRedirection(string? location)
    {
        var response = new HttpResponseMessage(HttpStatusCode.Found);
        response.Headers.Location = location is null ? null : new Uri(location, UriKind.RelativeOrAbsolute);

        return response;
    }

    private static async Task<byte[]> DownloadAsync(FakeGitHub gitHub)
    {
        using var releases = new GitHubReleases(gitHub);
        using var destination = new MemoryStream();
        await releases.DownloadAsync(Release, destination, TestContext.Current.CancellationToken);

        return destination.ToArray();
    }
}
