using NUnit.Framework;
using RoundCorners.Core;

namespace RoundCorners.Core.Tests;

public sealed class StartupRegistrationTests
{
    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    public void RejectsMissingExecutableBeforeChangingRegistry(string? path)
    {
        Assert.Throws<ArgumentException>(() => StartupRegistration.Apply(true, path));
    }
}
