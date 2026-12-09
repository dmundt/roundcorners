using NUnit.Framework;
using RoundCorners.Core;

namespace RoundCorners.Core.Tests;

public sealed class ConfigStoreTests
{
    private string _directory = null!;
    private string ConfigPath => Path.Combine(_directory, "config.json");

    [SetUp]
    public void SetUp() => _directory = Path.Combine(Path.GetTempPath(), $"RoundCorners.Tests-{Guid.NewGuid():N}");

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Test]
    public void RoundTripsUserSettings()
    {
        var config = new AppConfig
        {
            Enabled = false,
            Radius = 36,
            StartWithWindows = false,
            Color = "#123456",
            ExcludedMonitors = ["monitor-a"],
        };
        Assert.That(ConfigStore.Save(config, ConfigPath), Is.True);

        AppConfig loaded = ConfigStore.Load(ConfigPath);
        Assert.Multiple(() =>
        {
            Assert.That(loaded.Enabled, Is.False);
            Assert.That(loaded.Radius, Is.EqualTo(36));
            Assert.That(loaded.StartWithWindows, Is.False);
            Assert.That(loaded.Color, Is.EqualTo("#123456"));
            Assert.That(loaded.ExcludedMonitors, Is.EqualTo(new[] { "monitor-a" }));
        });
    }

    [Test]
    public void RepairsInvalidValues()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(ConfigPath, """
            {"radius": 500, "color": "invalid", "excludedMonitors": ["a", "a", ""], "enabled": false}
            """);

        AppConfig loaded = ConfigStore.Load(ConfigPath);
        Assert.Multiple(() =>
        {
            Assert.That(loaded.Radius, Is.EqualTo(100));
            Assert.That(loaded.Color, Is.EqualTo("#000000"));
            Assert.That(loaded.ExcludedMonitors, Is.EqualTo(new[] { "a" }));
            Assert.That(loaded.Enabled, Is.False);
        });
    }

    [Test]
    public void MissingFileReturnsDefaultsWithoutCreatingConfiguration()
    {
        AppConfig loaded = ConfigStore.Load(ConfigPath);

        Assert.Multiple(() =>
        {
            Assert.That(loaded.Enabled, Is.True);
            Assert.That(loaded.Radius, Is.EqualTo(AppConfig.DefaultRadius));
            Assert.That(loaded.StartWithWindows, Is.True);
            Assert.That(loaded.Color, Is.EqualTo(AppConfig.DefaultColor));
            Assert.That(loaded.ExcludedMonitors, Is.Empty);
            Assert.That(File.Exists(ConfigPath), Is.False);
        });
    }

    [Test]
    public void LoadsCaseInsensitiveSettingsWithCommentsAndTrailingCommas()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(ConfigPath, """
            {
                // Edited by hand.
                "RADIUS": 30,
                "COLOR": "#aBcDeF",
                "EXCLUDEDMONITORS": ["monitor-a",],
            }
            """);

        AppConfig loaded = ConfigStore.Load(ConfigPath);

        Assert.Multiple(() =>
        {
            Assert.That(loaded.Radius, Is.EqualTo(30));
            Assert.That(loaded.Color, Is.EqualTo("#ABCDEF"));
            Assert.That(loaded.ExcludedMonitors, Is.EqualTo(new[] { "monitor-a" }));
            Assert.That(loaded.Enabled, Is.True);
        });
    }

    [Test]
    public void NullMonitorListIsRepairedWithoutLosingOtherSettings()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(ConfigPath, """{"radius": 40, "excludedMonitors": null}""");

        AppConfig loaded = ConfigStore.Load(ConfigPath);

        Assert.Multiple(() =>
        {
            Assert.That(loaded.Radius, Is.EqualTo(40));
            Assert.That(loaded.ExcludedMonitors, Is.Empty);
        });
    }

    [Test]
    public void SavingAgainReplacesPreviousSettings()
    {
        Assert.That(ConfigStore.Save(new AppConfig { Radius = 10, ExcludedMonitors = ["old"] }, ConfigPath), Is.True);
        Assert.That(ConfigStore.Save(new AppConfig { Radius = 50, ExcludedMonitors = ["new"] }, ConfigPath), Is.True);

        AppConfig loaded = ConfigStore.Load(ConfigPath);

        Assert.Multiple(() =>
        {
            Assert.That(loaded.Radius, Is.EqualTo(50));
            Assert.That(loaded.ExcludedMonitors, Is.EqualTo(new[] { "new" }));
            Assert.That(File.Exists(ConfigPath + ".tmp"), Is.False);
        });
    }
}
