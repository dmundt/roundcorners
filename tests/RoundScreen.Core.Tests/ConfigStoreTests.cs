using NUnit.Framework;
using RoundScreen.Core;

namespace RoundScreen.Core.Tests;

public sealed class ConfigStoreTests
{
    private string _directory = null!;
    private string ConfigPath => Path.Combine(_directory, "config.json");

    [SetUp]
    public void SetUp() => _directory = Path.Combine(Path.GetTempPath(), $"RoundScreen.Tests-{Guid.NewGuid():N}");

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
}
