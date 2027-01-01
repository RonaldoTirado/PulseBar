using System.Reflection;

namespace Pulsebar.Bar;

internal sealed record AppVersion(string Number, string? Commit)
{
    private const int ShortCommitLength = 7;

    public static AppVersion Current { get; } = Parse(
        typeof(AppVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion);

    public Version ToVersion()
    {
        return Version.Parse(Number);
    }

    public static AppVersion Parse(string informationalVersion)
    {
        var parts = informationalVersion.Split('+', count: 2);
        var commit = parts.Length == 2 && parts[1].Length >= ShortCommitLength
            ? parts[1][..ShortCommitLength]
            : null;

        return new AppVersion(parts[0], commit);
    }
}
