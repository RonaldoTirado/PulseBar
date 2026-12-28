using System.Text.Json;
using Pulsebar.Core.Settings;

namespace Pulsebar.Storage;

public sealed class JsonSettingsStore : ISettingsStore
{
    private const int MaximumFileBytes = 64 * 1024;

    private readonly string _path;
    private readonly string _temporaryPath;

    public JsonSettingsStore(string path)
    {
        _path = Path.GetFullPath(path);
        _temporaryPath = $"{_path}.tmp";
    }

    private static ReadOnlySpan<byte> Utf8ByteOrderMark => [0xEF, 0xBB, 0xBF];

    public static JsonSettingsStore ForCurrentUser()
    {
        var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        return new JsonSettingsStore(Path.Combine(localData, "pulsebar", "settings.json"));
    }

    public LoadedSettings Load()
    {
        try
        {
            return ReadFile();
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return new LoadedSettings(BarSettings.Default, SettingsLoadStatus.Missing);
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            return new LoadedSettings(BarSettings.Default, SettingsLoadStatus.Damaged);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new LoadedSettings(BarSettings.Default, SettingsLoadStatus.Unreadable);
        }
    }

    public void Save(BarSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);

        try
        {
            WriteTemporaryFile(settings);
            File.Move(_temporaryPath, _path, overwrite: true);
        }
        catch
        {
            DeleteTemporaryFile();
            throw;
        }
    }

    private LoadedSettings ReadFile()
    {
        using var stream = new FileStream(
            _path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);

        if (stream.Length > MaximumFileBytes)
        {
            return new LoadedSettings(BarSettings.Default, SettingsLoadStatus.Damaged);
        }

        var content = new byte[stream.Length];
        stream.ReadExactly(content);

        return SettingsJsonReader.Read(WithoutByteOrderMark(content));
    }

    private static ReadOnlyMemory<byte> WithoutByteOrderMark(byte[] content)
    {
        return content.AsSpan().StartsWith(Utf8ByteOrderMark)
            ? content.AsMemory(Utf8ByteOrderMark.Length)
            : content;
    }

    private void WriteTemporaryFile(BarSettings settings)
    {
        using var stream = new FileStream(_temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None);

        SettingsJsonWriter.Write(stream, settings);
        stream.Flush(flushToDisk: true);
    }

    private void DeleteTemporaryFile()
    {
        try
        {
            File.Delete(_temporaryPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }
}
