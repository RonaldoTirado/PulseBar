using System.Text.Json;
using System.Text.RegularExpressions;

namespace Pulsebar.Updates;

internal static partial class ReleaseReader
{
    private const long MaximumInstallerBytes = 300 * 1024 * 1024;

    private static readonly JsonDocumentOptions Options = new()
    {
        AllowDuplicateProperties = false,
        MaxDepth = 16,
    };

    public static Release Read(ReadOnlyMemory<byte> json)
    {
        try
        {
            using var document = JsonDocument.Parse(json, Options);

            return Read(document.RootElement);
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or KeyNotFoundException or FormatException)
        {
            throw new InvalidDataException("The release is not valid.", exception);
        }
    }

    private static Release Read(JsonElement root)
    {
        var tag = TagPattern().Match(root.GetProperty("tag_name").GetString() ?? string.Empty);

        if (!tag.Success || root.GetProperty("draft").GetBoolean() || root.GetProperty("prerelease").GetBoolean())
        {
            throw new InvalidDataException("The release is not a published version.");
        }

        var release = new Release(Version.Parse(tag.Groups["version"].ValueSpan), 0, string.Empty);
        var installers = root.GetProperty("assets")
            .EnumerateArray()
            .Where(asset => asset.GetProperty("name").GetString() == release.InstallerName)
            .ToList();

        if (installers is not [var installer])
        {
            throw new InvalidDataException("The release does not have exactly one installer.");
        }

        var size = installer.GetProperty("size").GetInt64();
        var digest = DigestPattern().Match(installer.GetProperty("digest").GetString() ?? string.Empty);

        if (size is < 1 or > MaximumInstallerBytes || !digest.Success)
        {
            throw new InvalidDataException("The installer does not have a valid size and hash.");
        }

        return release with { InstallerBytes = size, InstallerSha256 = digest.Groups["hash"].Value };
    }

    [GeneratedRegex(@"\Av(?<version>(0|[1-9][0-9]{0,3})(\.(0|[1-9][0-9]{0,3})){2})\z", RegexOptions.CultureInvariant)]
    private static partial Regex TagPattern();

    [GeneratedRegex(@"\Asha256:(?<hash>[0-9a-f]{64})\z", RegexOptions.CultureInvariant)]
    private static partial Regex DigestPattern();
}
