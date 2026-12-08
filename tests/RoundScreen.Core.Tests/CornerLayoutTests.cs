using NUnit.Framework;
using RoundScreen.Core;

namespace RoundScreen.Core.Tests;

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
}
