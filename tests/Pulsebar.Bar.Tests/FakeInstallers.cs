using System.IO;
using System.Security.Cryptography;
using Pulsebar.Updates;

namespace Pulsebar.Bar.Tests;

internal sealed class FakeInstallers : IInstallerSource
{
    public static byte[] Content { get; } = [1, 2, 3];

    public static string Hash { get; } = Convert.ToHexStringLower(SHA256.HashData(Content));

    public Exception? Failure { get; set; }

    public int DownloadCount { get; private set; }

    public async Task DownloadAsync(Release release, Stream destination, CancellationToken stopping)
    {
        DownloadCount++;

        if (Failure is not null)
        {
            throw Failure;
        }

        await destination.WriteAsync(Content, stopping);
    }
}
