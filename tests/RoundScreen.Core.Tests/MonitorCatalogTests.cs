using NUnit.Framework;
using RoundScreen.Core;

namespace RoundScreen.Core.Tests;

public sealed class MonitorCatalogTests
{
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
