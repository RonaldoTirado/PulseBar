using System.Net;
using System.Text.Json.Nodes;

namespace Pulsebar.Updates.Tests;

public class GitHubReleasesTests
{
    private static readonly string Hash = new('a', 64);

    [Fact]
    public async Task TheLatestReleaseIsRead()
    {
        var release = await ReadAsync(CreateJson());

        Assert.Equal(new Release(new Version(1, 14, 0), 1000, Hash), release);
        Assert.Equal("pulsebar-setup-1.14.0.exe", release.InstallerName);
    }

    [Fact]
    public async Task OnlyTheFixedAddressIsAskedAndNothingOfTheUserIsSent()
    {
        using var gitHub = new FakeGitHub(HttpStatusCode.OK, CreateJson().ToJsonString());
        using var releases = new GitHubReleases(gitHub);

        await releases.ReadLatestAsync(TestContext.Current.CancellationToken);

        var request = Assert.Single(gitHub.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://api.github.com/repos/RonaldoTirado/PulseBar/releases/latest", request.RequestUri!.AbsoluteUri);
        Assert.Null(request.Content);
        Assert.Equal(["Accept", "User-Agent", "X-GitHub-Api-Version"], request.Headers.Select(header => header.Key).Order());
        Assert.Equal("PulseBar", request.Headers.UserAgent.ToString());
    }

    [Theory]
    [InlineData("1.14.0")]
    [InlineData("v1.14")]
    [InlineData("v1.14.0.1")]
    [InlineData("v01.14.0")]
    [InlineData("v1.14.0-beta")]
    [InlineData("v1.14.0\n")]
    [InlineData("v1.14.99999")]
    [InlineData("v1.14.٣")]
    [InlineData("v1.14.0/../../x")]
    [InlineData("")]
    [InlineData(null)]
    public async Task AnInvalidVersionIsRejected(string? tag)
    {
        await AssertRejectedAsync(json => json["tag_name"] = tag);
    }

    [Theory]
    [InlineData("draft")]
    [InlineData("prerelease")]
    public async Task AnUnfinishedReleaseIsRejected(string field)
    {
        await AssertRejectedAsync(json => json[field] = true);
        await AssertRejectedAsync(json => json.Remove(field));
        await AssertRejectedAsync(json => json[field] = "false");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData((300L * 1024 * 1024) + 1)]
    public async Task AnInvalidSizeIsRejected(long size)
    {
        await AssertRejectedAsync(json => GetInstaller(json)["size"] = size);
    }

    [Fact]
    public async Task ASizeThatIsNotAWholeNumberIsRejected()
    {
        await AssertRejectedAsync(json => GetInstaller(json)["size"] = "1000");
        await AssertRejectedAsync(json => GetInstaller(json)["size"] = 10.5);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("sha256:abc")]
    [InlineData("sha1:aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [InlineData("sha256:gaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public async Task AnInvalidHashIsRejected(string? digest)
    {
        await AssertRejectedAsync(json => GetInstaller(json)["digest"] = digest);
    }

    [Fact]
    public async Task ExactlyOneInstallerOfThatVersionIsRequired()
    {
        await AssertRejectedAsync(json => GetInstaller(json)["name"] = "pulsebar-setup-1.13.0.exe");
        await AssertRejectedAsync(json => json["assets"]!.AsArray().Add(GetInstaller(json).DeepClone()));
        await AssertRejectedAsync(json => json["assets"] = new JsonArray());
        await AssertRejectedAsync(json => json["assets"] = "none");
        await AssertRejectedAsync(json => json.Remove("assets"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{ \"tag_name\": \"v1.14.0\", \"tag_name\": \"v1.15.0\" }")]
    [InlineData("[[[[[[[[[[[[[[[[[[1]]]]]]]]]]]]]]]]]]")]
    public async Task ABrokenResponseIsRejected(string body)
    {
        await Assert.ThrowsAsync<InvalidDataException>(() => ReadAsync(HttpStatusCode.OK, body));
    }

    [Theory]
    [InlineData(HttpStatusCode.Found)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task AnotherStatusIsRejectedEvenWithAValidBody(HttpStatusCode status)
    {
        var failure = await Assert.ThrowsAsync<HttpRequestException>(() => ReadAsync(status, CreateJson().ToJsonString()));

        Assert.Equal(status, failure.StatusCode);
    }

    [Fact]
    public async Task AnOversizedResponseIsRejected()
    {
        var json = CreateJson();
        json["body"] = new string('a', 1024 * 1024);

        var failure = await Assert.ThrowsAsync<HttpRequestException>(() => ReadAsync(HttpStatusCode.OK, json.ToJsonString()));

        Assert.Equal(HttpRequestError.ConfigurationLimitExceeded, failure.HttpRequestError);
    }

    private static JsonObject CreateJson()
    {
        return new JsonObject
        {
            ["tag_name"] = "v1.14.0",
            ["draft"] = false,
            ["prerelease"] = false,
            ["unknown"] = 1,
            ["assets"] = new JsonArray(
                new JsonObject { ["name"] = "pulsebar-setup-1.14.0.exe", ["size"] = 1000, ["digest"] = $"sha256:{Hash}" },
                new JsonObject { ["name"] = "pulsebar-setup-1.14.0.exe.sha256", ["size"] = 92, ["digest"] = null }),
        };
    }

    private static JsonObject GetInstaller(JsonObject json)
    {
        return json["assets"]![0]!.AsObject();
    }

    private static async Task AssertRejectedAsync(Action<JsonObject> change)
    {
        var json = CreateJson();
        change(json);

        await Assert.ThrowsAsync<InvalidDataException>(() => ReadAsync(json));
    }

    private static Task<Release> ReadAsync(JsonObject json)
    {
        return ReadAsync(HttpStatusCode.OK, json.ToJsonString());
    }

    private static async Task<Release> ReadAsync(HttpStatusCode status, string body)
    {
        using var gitHub = new FakeGitHub(status, body);
        using var releases = new GitHubReleases(gitHub);

        return await releases.ReadLatestAsync(TestContext.Current.CancellationToken);
    }
}
