using NUnit.Framework;
using RoundCorners.Core;

namespace RoundCorners.Core.Tests;

public sealed class MonitorCatalogTests
{
    [Test]
    public void DescribesMonitorWithFriendlyNameAndDisplayNumber()
    {
        var monitor = new MonitorInfo("stable-id", @"\\.\DISPLAY2", new(0, 0, 1920, 1080), 96, true)
        {
            FriendlyName = "  Dell U2723QE  ",
        };

        Assert.That(MonitorCatalog.Describe(monitor), Is.EqualTo("Display 2 — Dell U2723QE — 1920 × 1080 (primary)"));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void DescribesMonitorWithoutFriendlyName(string? friendlyName)
    {
        var monitor = new MonitorInfo("stable-id", @"\\.\DISPLAY1", new(0, 0, 1280, 720), 96, false)
        {
            FriendlyName = friendlyName,
        };

        Assert.That(MonitorCatalog.Describe(monitor), Is.EqualTo("Display 1 — 1280 × 720"));
    }

    [Test]
    public void EnumeratesConcurrentlyWithoutSharingCallbackState()
    {
        var results = new List<MonitorInfo>[64];
        Parallel.For(0, results.Length, i =>
        {
            results[i] = MonitorCatalog.Enumerate();
        });
        Assert.That(results.SelectMany(monitors => monitors).All(m => m.Dpi > 0), Is.True);
    }
}
