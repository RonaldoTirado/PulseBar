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
        Assert.Equal(BarBackground.SameAsTaskbar, loaded.Settings.Background);
        Assert.Equal("monitor-2", loaded.Settings.Placement.MonitorId);
        Assert.Equal(
            settings.Placement.Positions.OrderBy(pair => pair.Key, StringComparer.Ordinal),
            loaded.Settings.Placement.Positions.OrderBy(pair => pair.Key, StringComparer.Ordinal));
        Assert.Equal(["disk-ñ", "gpu-2"], loaded.Settings.Visibility.HiddenIds.Order(StringComparer.Ordinal));
        Assert.All(
            Enum.GetValues<Metric>(),
            metric => Assert.Equal(settings.GetThresholds(metric), loaded.Settings.GetThresholds(metric)));
    }

    [Fact]
    public void TheFolderNameIsCorrectedWithoutLosingTheSettings()
    {
        _store.Save(CreateCustomSettings());
        var renamed = new JsonSettingsStore(Path.Combine(_directory, "Profile", "settings.json"));

        var loaded = renamed.Load();

        Assert.Equal(SettingsLoadStatus.Loaded, loaded.Status);
        Assert.Equal(BarBackground.SameAsTaskbar, loaded.Settings.Background);
        Assert.Equal(["Profile"], new DirectoryInfo(_directory).EnumerateDirectories().Select(folder => folder.Name));
    }

    [Fact]
    public void AFolderThatCannotBeRenamedIsStillRead()
    {
        _store.Save(CreateCustomSettings());
        var renamed = new JsonSettingsStore(Path.Combine(_directory, "Profile", "settings.json"));
        using var inUse = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

        var loaded = renamed.Load();

        Assert.Equal(SettingsLoadStatus.Loaded, loaded.Status);
        Assert.Equal(BarBackground.SameAsTaskbar, loaded.Settings.Background);
        Assert.Equal(["profile"], new DirectoryInfo(_directory).EnumerateDirectories().Select(folder => folder.Name));
    }

    [Theory]
    [InlineData(BarAnchor.TopLeft)]
    [InlineData(BarAnchor.TopCenter)]
    [InlineData(BarAnchor.TopRight)]
    public void AnAnchorIsLoadedBackWithAndWithoutAMonitor(BarAnchor anchor)
    {
        foreach (var settings in new[] { BarSettings.Default, CreateCustomSettings() })
        {
            var placement = settings.Placement.AnchoredAt(anchor);
            _store.Save(settings.WithPlacement(placement));

            var loaded = _store.Load();

            Assert.Equal(SettingsLoadStatus.Loaded, loaded.Status);
            Assert.Equal(anchor, loaded.Settings.Placement.ChosenAnchor);
            Assert.Equal(placement.MonitorId, loaded.Settings.Placement.MonitorId);
        }
    }

    [Fact]
    public void APlaceSavedBeforeTheAnchorsExistedIsKept()
    {
        WriteFile("{ \"placement\": { \"monitor\": \"a\", \"positions\": { \"a\": { \"left\": 650, \"top\": 0 } } } }");

        var loaded = _store.Load();

        Assert.Equal(SettingsLoadStatus.Loaded, loaded.Status);
        Assert.Equal(650, loaded.Settings.Placement.Positions["a"].Left);
        Assert.Equal(BarAnchor.TopCenter, loaded.Settings.Placement.Anchor);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheReservedSpaceIsLoadedBack(bool reservesSpace)
    {
        _store.Save(CreateCustomSettings().WithReservedSpace(reservesSpace));

        var loaded = _store.Load();

        Assert.Equal(SettingsLoadStatus.Loaded, loaded.Status);
        Assert.Equal(reservesSpace, loaded.Settings.ReservesSpace);
    }

    [Fact]
    public void AFileSavedBeforeTheReservedSpaceExistedKeepsTheFloatingBar()
    {
        WriteFile("{ \"background\": \"transparent\", \"placement\": { \"anchor\": \"top_left\", \"positions\": {} } }");

        var loaded = _store.Load();

        Assert.Equal(SettingsLoadStatus.Loaded, loaded.Status);
        Assert.False(loaded.Settings.ReservesSpace);
        Assert.Equal(BarBackground.Transparent, loaded.Settings.Background);
        Assert.Equal(BarAnchor.TopLeft, loaded.Settings.Placement.Anchor);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void InternetAndDateTimeAreLoadedBackSeparately(bool showsInternet, bool showsDateTime)
    {
        _store.Save(CreateCustomSettings().WithInternet(showsInternet).WithDateTime(showsDateTime));

        var loaded = _store.Load();

        Assert.Equal(SettingsLoadStatus.Loaded, loaded.Status);
        Assert.Equal((showsInternet, showsDateTime), (loaded.Settings.ShowsInternet, loaded.Settings.ShowsDateTime));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WindowCenteringIsLoadedBack(bool isEnabled)
    {
        _store.Save(CreateCustomSettings().WithWindowCentering(isEnabled));

        var loaded = _store.Load();

        Assert.Equal(SettingsLoadStatus.Loaded, loaded.Status);
        Assert.Equal(isEnabled, loaded.Settings.CentersWindow);
    }

    [Fact]
    public void AFileSavedBeforeWindowCenteringExistedTurnsItOn()
    {
        WriteFile("{ \"shows_internet\": false }");

        Assert.True(_store.Load().Settings.CentersWindow);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheUpdateSearchIsLoadedBack(bool isEnabled)
    {
        _store.Save(CreateCustomSettings().WithUpdateSearch(isEnabled));

        var loaded = _store.Load();

        Assert.Equal(SettingsLoadStatus.Loaded, loaded.Status);
        Assert.Equal(isEnabled, loaded.Settings.SearchesUpdates);
    }

    [Fact]
    public void AFileSavedBeforeTheUpdateSearchExistedTurnsItOn()
    {
        WriteFile("{ \"shows_internet\": false }");

        Assert.True(_store.Load().Settings.SearchesUpdates);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("\"true\"")]
    [InlineData("null")]
    [InlineData("[true]")]
    public void AnInvalidUpdateSearchTurnsItOff(string value)
    {
        WriteFile($"{{ \"searches_updates\": {value}, \"background\": \"transparent\" }}");

        var loaded = _store.Load();

        Assert.Equal(SettingsLoadStatus.PartiallyInvalid, loaded.Status);
        Assert.False(loaded.Settings.SearchesUpdates);
        Assert.Equal(BarBackground.Transparent, loaded.Settings.Background);
    }

    [Fact]
    public void TheRetiredUserNameFieldIsIgnoredAndNotSavedAgain()
    {
        WriteFile("{ \"shows_user_name\": true, \"shows_internet\": false }");

        var loaded = _store.Load();
        _store.Save(loaded.Settings);

        Assert.Equal(SettingsLoadStatus.Loaded, loaded.Status);
        Assert.False(loaded.Settings.ShowsInternet);
        Assert.DoesNotContain("user_name", File.ReadAllText(_path), StringComparison.Ordinal);
    }

    [Fact]
    public void AFileSavedBeforeInternetAndDateTimeExistedShowsBoth()
    {
        WriteFile("{ \"opacity_percent\": 50, \"reserves_space\": true }");

        var loaded = _store.Load();

        Assert.Equal(SettingsLoadStatus.Loaded, loaded.Status);
        Assert.True(loaded.Settings.ShowsInternet);
        Assert.True(loaded.Settings.ShowsDateTime);
        Assert.True(loaded.Settings.ReservesSpace);
    }

    [Theory]
    [InlineData(TaskbarBackground.Normal, "normal")]
    [InlineData(TaskbarBackground.Transparent, "transparent")]
    [InlineData(TaskbarBackground.Black, "black")]
    public void TheTaskbarBackgroundIsLoadedBack(TaskbarBackground background, string name)
    {
        _store.Save(CreateCustomSettings().WithTaskbarBackground(background));

        var loaded = _store.Load();

        Assert.Equal(SettingsLoadStatus.Loaded, loaded.Status);
        Assert.Equal(background, loaded.Settings.TaskbarBackground);
        Assert.Contains($"\"taskbar_background\": \"{name}\"", File.ReadAllText(_path), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(BarBackground.Black, "black")]
    [InlineData(BarBackground.Transparent, "transparent")]
    [InlineData(BarBackground.SameAsTaskbar, "same_as_taskbar")]
    public void TheBarBackgroundIsLoadedBack(BarBackground background, string name)
    {
        _store.Save(CreateCustomSettings().WithBackground(background));

        var loaded = _store.Load();

        Assert.Equal(SettingsLoadStatus.Loaded, loaded.Status);
        Assert.Equal(background, loaded.Settings.Background);
        Assert.Contains($"\"background\": \"{name}\"", File.ReadAllText(_path), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"opacity_percent\": 0", BarBackground.Transparent)]
    [InlineData("\"opacity_percent\": 1", BarBackground.Black)]
    [InlineData("\"opacity_percent\": 50", BarBackground.Black)]
    [InlineData("\"opacity_percent\": 100", BarBackground.Black)]
    [InlineData("\"opacity_percent\": 0, \"background\": \"black\"", BarBackground.Black)]
    [InlineData("\"opacity_percent\": 500, \"background\": \"transparent\"", BarBackground.Transparent)]
    public void TheRetiredOpacityIsConvertedAndNotSavedAgain(string fields, BarBackground expected)
    {
        WriteFile($"{{ {fields} }}");

        var loaded = _store.Load();
        _store.Save(loaded.Settings);

        Assert.Equal(SettingsLoadStatus.Loaded, loaded.Status);
        Assert.Equal(expected, loaded.Settings.Background);
        Assert.DoesNotContain("opacity", File.ReadAllText(_path), StringComparison.Ordinal);
    }

    [Fact]
    public void AFileSavedBeforeTheTaskbarBackgroundExistedKeepsItNormal()
    {
        WriteFile("{ \"opacity_percent\": 50 }");

        var loaded = _store.Load();

        Assert.Equal(SettingsLoadStatus.Loaded, loaded.Status);
        Assert.Equal(TaskbarBackground.Normal, loaded.Settings.TaskbarBackground);
    }

    [Fact]
    public void SavingReplacesTheFileAndLeavesNoTemporaryCopy()
    {
        _store.Save(BarSettings.Default);
        _store.Save(CreateCustomSettings());

        Assert.Equal(BarBackground.SameAsTaskbar, _store.Load().Settings.Background);
        Assert.Equal([_path], Directory.GetFiles(Path.GetDirectoryName(_path)!));
    }

    [Fact]
    public void AnInterruptedWriteDoesNotAffectTheSavedSettings()
    {
        _store.Save(CreateCustomSettings());
        File.WriteAllText($"{_path}.tmp", "{ \"opacity_percent\": 9");

        Assert.Equal(BarBackground.SameAsTaskbar, _store.Load().Settings.Background);

        _store.Save(BarSettings.Default);

        Assert.Equal(BarBackground.Black, _store.Load().Settings.Background);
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

        Assert.Equal(BarBackground.SameAsTaskbar, _store.Load().Settings.Background);
        Assert.False(File.Exists($"{_path}.tmp"));
    }

    [Theory]
    [InlineData("{ \"opacity_percent\": 45")]
    [InlineData("{ \"opacity_percent\": 101, \"hidden_components\": [\"gpu-2\"] }")]
    public void SavingOverAFileWithProblemsKeepsACopyOfTheOriginal(string content)
    {
        WriteFile(content);
        _store.Load();

        _store.Save(BarSettings.Default);
        _store.Save(CreateCustomSettings());

        Assert.Equal(content, File.ReadAllText($"{_path}.bak"));
        Assert.Equal(BarBackground.SameAsTaskbar, _store.Load().Settings.Background);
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
    [InlineData("{ \"background\": \"red\" }")]
    [InlineData("{ \"background\": \"Transparent\" }")]
    [InlineData("{ \"background\": 1 }")]
    [InlineData("{ \"background\": null }")]
    [InlineData("{ \"background\": \"red\", \"opacity_percent\": 0 }")]
    [InlineData("{ \"opacity_percent\": 101 }")]
    [InlineData("{ \"opacity_percent\": -1 }")]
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
    [InlineData("{ \"reserves_space\": 1 }")]
    [InlineData("{ \"reserves_space\": \"true\" }")]
    [InlineData("{ \"reserves_space\": null }")]
    [InlineData("{ \"reserves_space\": [true] }")]
    [InlineData("{ \"shows_internet\": 0 }")]
    [InlineData("{ \"shows_internet\": \"false\" }")]
    [InlineData("{ \"shows_internet\": null }")]
    [InlineData("{ \"shows_date_time\": 0 }")]
    [InlineData("{ \"shows_date_time\": \"false\" }")]
    [InlineData("{ \"shows_date_time\": null }")]
    [InlineData("{ \"centers_window\": 0 }")]
    [InlineData("{ \"centers_window\": \"false\" }")]
    [InlineData("{ \"centers_window\": null }")]
    [InlineData("{ \"taskbar_background\": \"red\" }")]
    [InlineData("{ \"taskbar_background\": \"Black\" }")]
    [InlineData("{ \"taskbar_background\": \"\" }")]
    [InlineData("{ \"taskbar_background\": 2 }")]
    [InlineData("{ \"taskbar_background\": null }")]
    [InlineData("{ \"taskbar_background\": [\"black\"] }")]
    [InlineData("{ \"placement\": 5 }")]
    [InlineData("{ \"placement\": { \"monitor\": \"a\" } }")]
    [InlineData("{ \"placement\": { \"anchor\": \"bottom\", \"positions\": {} } }")]
    [InlineData("{ \"placement\": { \"anchor\": 1, \"positions\": {} } }")]
    [InlineData("{ \"placement\": { \"anchor\": null, \"positions\": {} } }")]
    [InlineData("{ \"placement\": { \"monitor\": \" \", \"positions\": {} } }")]
    [InlineData("{ \"placement\": { \"positions\": { \"a\": { \"left\": 1, \"top\": 1 } } } }")]
    [InlineData("{ \"placement\": { \"monitor\": 1, \"positions\": { \"a\": { \"left\": 1, \"top\": 1 } } } }")]
    [InlineData("{ \"placement\": { \"monitor\": \"b\", \"positions\": { \"a\": { \"left\": 1, \"top\": 1 } } } }")]
    [InlineData("{ \"placement\": { \"monitor\": \"a\", \"positions\": { \"a\": { \"left\": -1, \"top\": 1 } } } }")]
    [InlineData("{ \"placement\": { \"monitor\": \"a\", \"positions\": { \"a\": { \"left\": 1, \"top\": 32768 } } } }")]
    [InlineData("{ \"placement\": { \"monitor\": \"a\", \"positions\": { \"a\": { \"left\": 1 } } } }")]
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
              "opacity_percent": 101,
              "hidden_components": ["gpu-2"]
            }
            """);

        var loaded = _store.Load();

        Assert.Equal(SettingsLoadStatus.PartiallyInvalid, loaded.Status);
        Assert.Equal(new Thresholds(50, 60), loaded.Settings.GetThresholds(Metric.Usage));
        Assert.Equal(new Thresholds(60, 80), loaded.Settings.GetThresholds(Metric.CpuTemperature));
        Assert.Equal(BarBackground.Black, loaded.Settings.Background);
        Assert.Equal(["gpu-2"], loaded.Settings.Visibility.HiddenIds);
    }

    [Fact]
    public void AbsentAndUnknownFieldsAreAccepted()
    {
        WriteFile("{ \"background\": \"transparent\", \"unknown\": true }");

        var loaded = _store.Load();

        Assert.Equal(SettingsLoadStatus.Loaded, loaded.Status);
        Assert.Equal(BarBackground.Transparent, loaded.Settings.Background);
        Assert.Equal(new Thresholds(60, 80), loaded.Settings.GetThresholds(Metric.Usage));
    }

    [Fact]
    public void AFileWithByteOrderMarkIsAccepted()
    {
        WriteFile("\uFEFF{ \"background\": \"transparent\" }");

        Assert.Equal(BarBackground.Transparent, _store.Load().Settings.Background);
    }

    private static BarSettings CreateCustomSettings()
    {
        var settings = BarSettings.Default.WithBackground(BarBackground.SameAsTaskbar);

        foreach (var metric in Enum.GetValues<Metric>())
        {
            Assert.True(settings.TryWithThresholds(metric, 10 + (int)metric, 40 + (int)metric, out var updated));
            settings = updated;
        }

        Assert.True(BarPosition.TryCreate(0, BarPosition.Maximum, out var first));
        Assert.True(BarPosition.TryCreate(300, 20, out var second));

        return settings
            .WithVisibility(ComponentVisibility.FromHiddenIds(["gpu-2", "disk-ñ"]))
            .WithPlacement(BarPlacement.Initial.With(@"\\?\DISPLAY#A&1", first).With("monitor-2", second));
    }

    private void WriteFile(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, content);
    }

    private void AssertDefaults(SettingsLoadStatus expectedStatus)
    {
        var loaded = _store.Load();
        var searchesUpdates = expectedStatus is SettingsLoadStatus.Missing or SettingsLoadStatus.PartiallyInvalid;

        Assert.Equal(expectedStatus, loaded.Status);
        Assert.Equal(BarSettings.Default.WithUpdateSearch(searchesUpdates), loaded.Settings);
    }
}
