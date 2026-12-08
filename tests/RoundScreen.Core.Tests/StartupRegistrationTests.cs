using NUnit.Framework;
using RoundScreen.Core;

namespace RoundScreen.Core.Tests;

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
