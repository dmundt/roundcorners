using NUnit.Framework;
using RoundCorners.Core;

namespace RoundCorners.Core.Tests;

public sealed class AppConfigTests
{
    [TestCase(-1, 5)]
    [TestCase(5, 5)]
    [TestCase(100, 100)]
    [TestCase(101, 100)]
    public void NormalizeClampsRadiusAtSupportedBounds(int radius, int expected)
    {
        var config = new AppConfig { Radius = radius };

        config.Normalize();

        Assert.That(config.Radius, Is.EqualTo(expected));
    }

    [TestCase("#abcdef", "#ABCDEF", 0xABCDEFu)]
    [TestCase("#000001", "#000001", 0x000001u)]
    [TestCase("#FFFFFF", "#FFFFFF", 0xFFFFFFu)]
    [TestCase("123456", "#000000", 0u)]
    [TestCase("#12345", "#000000", 0u)]
    [TestCase("#GG0000", "#000000", 0u)]
    [TestCase(null, "#000000", 0u)]
    public void NormalizeCanonicalizesOrRepairsColor(string? color, string expected, uint rgb)
    {
        var config = new AppConfig { Color = color! };

        config.Normalize();

        Assert.Multiple(() =>
        {
            Assert.That(config.Color, Is.EqualTo(expected));
            Assert.That(config.ColorRgb, Is.EqualTo(rgb));
        });
    }

    [Test]
    public void NormalizeRemovesEmptyAndDuplicateMonitorIdsWithoutChangingTheirOrderOrCase()
    {
        var config = new AppConfig { ExcludedMonitors = ["monitor-a", "", "  ", "monitor-b", "monitor-a", "MONITOR-A"] };

        config.Normalize();

        Assert.That(config.ExcludedMonitors, Is.EqualTo(new[] { "monitor-a", "monitor-b", "MONITOR-A" }));
    }
}
