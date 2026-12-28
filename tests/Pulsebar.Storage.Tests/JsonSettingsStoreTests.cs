using Pulsebar.Core.Levels;
using Pulsebar.Core.Measurements;
using Pulsebar.Core.Settings;

namespace Pulsebar.Storage.Tests;

public sealed class JsonSettingsStoreTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("pulsebar-tests-").FullName;
    private readonly string _path;
    private readonly JsonSettingsStore _store;

    public JsonSettingsStoreTests()
    {
        _path = Path.Combine(_directory, "profile", "settings.json");
        _store = new JsonSettingsStore(_path);
    }

    public void Dispose()
    {
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void SavedSettingsAreLoadedBack()
    {
        var settings = CreateCustomSettings();

        _store.Save(settings);
        var loaded = _store.Load();

        Assert.Equal(SettingsLoadStatus.Loaded, loaded.Status);
        Assert.Equal(45, loaded.Settings.OpacityPercent);
        Assert.Equal(["disk-ñ", "gpu-2"], loaded.Settings.Visibility.HiddenIds.Order(StringComparer.Ordinal));
        Assert.All(
            Enum.GetValues<Metric>(),
            metric => Assert.Equal(settings.GetThresholds(metric), loaded.Settings.GetThresholds(metric)));
    }

    [Fact]
    public void SavingReplacesTheFileAndLeavesNoTemporaryCopy()
    {
        _store.Save(BarSettings.Default);
        _store.Save(CreateCustomSettings());

        Assert.Equal(45, _store.Load().Settings.OpacityPercent);
        Assert.Equal([_path], Directory.GetFiles(Path.GetDirectoryName(_path)!));
    }

    [Fact]
    public void AnInterruptedWriteDoesNotAffectTheSavedSettings()
    {
        _store.Save(CreateCustomSettings());
        File.WriteAllText($"{_path}.tmp", "{ \"opacity_percent\": 9");

        Assert.Equal(45, _store.Load().Settings.OpacityPercent);

        _store.Save(BarSettings.Default);

        Assert.Equal(80, _store.Load().Settings.OpacityPercent);
    }

    [Fact]
    public void AFailedSaveKeepsThePreviousFileAndReportsTheError()
    {
        _store.Save(CreateCustomSettings());

        using (new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            var error = Record.Exception(() => _store.Save(BarSettings.Default));

            Assert.True(error is IOException or UnauthorizedAccessException);
        }

        Assert.Equal(45, _store.Load().Settings.OpacityPercent);
        Assert.False(File.Exists($"{_path}.tmp"));
    }

    [Fact]
    public void AMissingFileGivesTheDefaults()
    {
        AssertDefaults(SettingsLoadStatus.Missing);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ \"opacity_percent\": 50")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{ \"opacity_percent\": 50, \"opacity_percent\": 60 }")]
    [InlineData("{ \"a\": [[[[[[[[[[1]]]]]]]]]] }")]
    public void ADamagedFileGivesTheDefaults(string content)
    {
        WriteFile(content);

        AssertDefaults(SettingsLoadStatus.Damaged);
    }

    [Theory]
    [InlineData("{ \"hidden_components\": [\"\\ud800\"] }")]
    [InlineData("{ \"\\ud800\": 1, \"opacity_percent\": 50 }")]
    public void AFileWithBrokenTextGivesTheDefaults(string content)
    {
        WriteFile(content);

        AssertDefaults(SettingsLoadStatus.Damaged);
    }

    [Fact]
    public void ARandomlyCorruptedFileNeverStopsTheLoad()
    {
        _store.Save(CreateCustomSettings());
        var original = File.ReadAllBytes(_path);
        var random = new Random(20261228);

        for (var attempt = 0; attempt < 500; attempt++)
        {
            var corrupted = original.ToArray();
            corrupted[random.Next(corrupted.Length)] = (byte)random.Next(256);
            corrupted[random.Next(corrupted.Length)] = (byte)random.Next(256);
            File.WriteAllBytes(_path, corrupted);

            Assert.NotNull(_store.Load().Settings);
        }
    }

    [Fact]
    public void AnOversizedFileIsNotRead()
    {
        WriteFile($"{{ \"opacity_percent\": 50 }}{new string(' ', 64 * 1024)}");

        AssertDefaults(SettingsLoadStatus.Damaged);
    }

    [Fact]
    public void ALockedFileGivesTheDefaults()
    {
        _store.Save(CreateCustomSettings());

        using var exclusiveLock = new FileStream(_path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        AssertDefaults(SettingsLoadStatus.Unreadable);
    }

    [Theory]
    [InlineData("{ \"opacity_percent\": 29 }")]
    [InlineData("{ \"opacity_percent\": \"50\" }")]
    [InlineData("{ \"opacity_percent\": 50.5 }")]
    [InlineData("{ \"opacity_percent\": 99999999999 }")]
    [InlineData("{ \"opacity_percent\": null }")]
    [InlineData("{ \"thresholds\": 5 }")]
    [InlineData("{ \"thresholds\": { \"usage\": 5 } }")]
    [InlineData("{ \"thresholds\": { \"usage\": { \"high\": 50 } } }")]
    [InlineData("{ \"thresholds\": { \"usage\": { \"high\": 90, \"critical\": 50 } } }")]
    [InlineData("{ \"thresholds\": { \"usage\": { \"high\": 90, \"critical\": 500 } } }")]
    [InlineData("{ \"hidden_components\": \"cpu\" }")]
    [InlineData("{ \"hidden_components\": [\"cpu\", 5] }")]
    [InlineData("{ \"hidden_components\": [\"cpu\", \" \"] }")]
    public void AnInvalidSettingGivesItsDefault(string content)
    {
        WriteFile(content);

        AssertDefaults(SettingsLoadStatus.PartiallyInvalid);
    }

    [Fact]
    public void AnInvalidSettingDoesNotAffectTheValidOnes()
    {
        WriteFile("""
            {
              "thresholds": {
                "usage": { "high": 50, "critical": 60 },
                "cpu_temperature": { "high": "hot", "critical": 90 }
              },
              "opacity_percent": 5,
              "hidden_components": ["gpu-2"]
            }
            """);

        var loaded = _store.Load();

        Assert.Equal(SettingsLoadStatus.PartiallyInvalid, loaded.Status);
        Assert.Equal(new Thresholds(50, 60), loaded.Settings.GetThresholds(Metric.Usage));
        Assert.Equal(new Thresholds(80, 95), loaded.Settings.GetThresholds(Metric.CpuTemperature));
        Assert.Equal(80, loaded.Settings.OpacityPercent);
        Assert.Equal(["gpu-2"], loaded.Settings.Visibility.HiddenIds);
    }

    [Fact]
    public void AbsentAndUnknownFieldsAreAccepted()
    {
        WriteFile("{ \"opacity_percent\": 50, \"unknown\": true }");

        var loaded = _store.Load();

        Assert.Equal(SettingsLoadStatus.Loaded, loaded.Status);
        Assert.Equal(50, loaded.Settings.OpacityPercent);
        Assert.Equal(new Thresholds(80, 95), loaded.Settings.GetThresholds(Metric.Usage));
    }

    [Fact]
    public void AFileWithByteOrderMarkIsAccepted()
    {
        WriteFile("\uFEFF{ \"opacity_percent\": 50 }");

        Assert.Equal(50, _store.Load().Settings.OpacityPercent);
    }

    private static BarSettings CreateCustomSettings()
    {
        Assert.True(BarSettings.Default.TryWithOpacity(45, out var settings));

        foreach (var metric in Enum.GetValues<Metric>())
        {
            Assert.True(settings.TryWithThresholds(metric, 10 + (int)metric, 40 + (int)metric, out settings));
        }

        return settings.WithVisibility(ComponentVisibility.FromHiddenIds(["gpu-2", "disk-ñ"]));
    }

    private void WriteFile(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, content);
    }

    private void AssertDefaults(SettingsLoadStatus expectedStatus)
    {
        var loaded = _store.Load();

        Assert.Equal(expectedStatus, loaded.Status);
        Assert.Same(BarSettings.Default, loaded.Settings);
    }
}
