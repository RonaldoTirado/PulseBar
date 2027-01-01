using System.Text.Json;
using Pulsebar.Core.Settings;

namespace Pulsebar.Storage;

public sealed class JsonSettingsStore : ISettingsStore
{
    private const int MaximumFileBytes = 64 * 1024;

    private readonly string _path;
    private readonly string _temporaryPath;
    private readonly string _backupPath;
    private bool _mustKeepOriginal;

    public JsonSettingsStore(string path)
    {
        _path = Path.GetFullPath(path);
        _temporaryPath = $"{_path}.tmp";
        _backupPath = $"{_path}.bak";
    }

    private static ReadOnlySpan<byte> Utf8ByteOrderMark => [0xEF, 0xBB, 0xBF];

    public static JsonSettingsStore ForCurrentUser()
    {
        var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        return new JsonSettingsStore(Path.Combine(localData, "PulseBar", "settings.json"));
    }

    public LoadedSettings Load()
    {
        CorrectFolderName();
        var loaded = LoadFile();
        _mustKeepOriginal = loaded.Status is not (SettingsLoadStatus.Loaded or SettingsLoadStatus.Missing);

        return loaded;
    }

    public void Save(BarSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);

        try
        {
            WriteTemporaryFile(settings);
            KeepOriginal();
            File.Move(_temporaryPath, _path, overwrite: true);
        }
        catch
        {
            DeleteTemporaryFile();
            throw;
        }
    }

    private void CorrectFolderName()
    {
        var folder = new DirectoryInfo(Path.GetDirectoryName(_path)!);

        try
        {
            var existing = folder.Parent?
                .EnumerateDirectories(folder.Name)
                .FirstOrDefault(found => string.Equals(found.Name, folder.Name, StringComparison.OrdinalIgnoreCase));

            if (existing is not null && existing.Name != folder.Name)
            {
                Directory.Move(existing.FullName, folder.FullName);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    private LoadedSettings LoadFile()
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
            return new LoadedSettings(SettingsJsonReader.Fallback, SettingsLoadStatus.Damaged);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new LoadedSettings(SettingsJsonReader.Fallback, SettingsLoadStatus.Unreadable);
        }
    }

    private void KeepOriginal()
    {
        if (_mustKeepOriginal && File.Exists(_path))
        {
            File.Copy(_path, _backupPath, overwrite: true);
        }

        _mustKeepOriginal = false;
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
            return new LoadedSettings(SettingsJsonReader.Fallback, SettingsLoadStatus.Damaged);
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
