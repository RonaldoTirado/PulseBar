namespace Pulsebar.Updates;

public sealed record Release(Version Version, long InstallerBytes, string InstallerSha256)
{
    public string InstallerName => $"pulsebar-setup-{Version}.exe";
}
