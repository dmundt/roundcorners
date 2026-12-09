using NUnit.Framework;
using RoundCorners.Core;

namespace RoundCorners.Core.Tests;

public sealed class CornerLayoutTests
{
    [Test]
    public void PlansMixedDpiAndNegativeCoordinates()
    {
        MonitorInfo[] monitors =
        [
            new("left", "left", new(-1920, -100, 0, 980), 144, false),
            new("right", "right", new(0, 0, 1920, 1080), 96, true),
        ];

        List<CornerPlacement> corners = CornerLayout.Plan(new AppConfig { Radius = 24 }, monitors);

        Assert.That(corners, Has.Count.EqualTo(8));
        Assert.That(corners[0], Is.EqualTo(new CornerPlacement(Corner.TopLeft, new(-1920, -100, -1884, -64))));
        Assert.That(corners[3], Is.EqualTo(new CornerPlacement(Corner.BottomRight, new(-36, 944, 0, 980))));
        Assert.That(corners[4], Is.EqualTo(new CornerPlacement(Corner.TopLeft, new(0, 0, 24, 24))));
    }

    [Test]
    public void SkipsExcludedAndInvalidMonitorsAndAllWhenDisabled()
    {
        MonitorInfo[] monitors =
        [
            new("excluded", "a", new(0, 0, 100, 100), 96, false),
            new("invalid", "b", new(0, 0, 0, 100), 96, false),
            new("included", "c", new(0, 0, 100, 100), 96, true),
        ];
        var config = new AppConfig { ExcludedMonitors = ["excluded"] };
        Assert.That(CornerLayout.Plan(config, monitors), Has.Count.EqualTo(4));
        config.Enabled = false;
        Assert.That(CornerLayout.Plan(config, monitors), Is.Empty);
    }

    [Test]
    public void CapsRadiusAtHalfMonitorSize()
    {
        int radius = CornerLayout.ScaleRadius(100, 192, new PixelRect(0, 0, 60, 30));
        Assert.That(radius, Is.EqualTo(15));
    }

    [TestCase(5, 0u, 5)]
    [TestCase(5, 144u, 8)]
    [TestCase(1, 48u, 1)]
    public void ScalesRadiusWithDefaultDpiAndRoundsHalfUp(int radius, uint dpi, int expected)
    {
        Assert.That(CornerLayout.ScaleRadius(radius, dpi, new PixelRect(0, 0, 100, 100)), Is.EqualTo(expected));
    }

    [Test]
    public void PlacesAllFourCornersWithinMonitorBounds()
    {
        MonitorInfo[] monitors = [new("monitor", "display", new(-100, 20, 200, 220), 96, true)];

        List<CornerPlacement> corners = CornerLayout.Plan(new AppConfig { Radius = 20 }, monitors);

        Assert.That(corners, Is.EqualTo(new[]
        {
            new CornerPlacement(Corner.TopLeft, new(-100, 20, -80, 40)),
            new CornerPlacement(Corner.TopRight, new(180, 20, 200, 40)),
            new CornerPlacement(Corner.BottomLeft, new(-100, 200, -80, 220)),
            new CornerPlacement(Corner.BottomRight, new(180, 200, 200, 220)),
        }));
    }

    [Test]
    public void ExcludesOnlyTheExactMonitorId()
    {
        MonitorInfo[] monitors =
        [
            new("display-a", "display-a", new(0, 0, 100, 100), 96, true),
            new("DISPLAY-A", "DISPLAY-A", new(100, 0, 200, 100), 96, false),
        ];

        List<CornerPlacement> corners = CornerLayout.Plan(new AppConfig { ExcludedMonitors = ["display-a"] }, monitors);

        Assert.That(corners, Has.Count.EqualTo(4));
        Assert.That(corners[0].Bounds.Left, Is.EqualTo(100));
    }
}
