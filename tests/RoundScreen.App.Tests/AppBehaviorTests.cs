using System.Reflection;
using NUnit.Framework;
using RoundScreen;
using RoundScreen.Core;

namespace RoundScreen.Tests;

[NonParallelizable]
public sealed class AppBehaviorTests
{
    [SetUp]
    public void SetUp()
    {
        ConfigStore.Result = true;
        App.SaveConfig();
        ConfigStore.Calls = 0;
        App.Config.Enabled = false;
        App.Config.StartWithWindows = true;
        App.Config.ExcludedMonitors.Clear();
        StartupRegistration.Fail = false;
        StartupRegistration.Calls = 0;
        ControlMessages.StopFails = false;
        ControlMessages.StopCalls = 0;
        MonitorCatalog.Calls = 0;
        Overlays.ApplyCalls = 0;
        Log.Errors = 0;
    }

    [Test]
    public void FailedEnableSaveReturnsFailureAndRetriesWithoutLosingState()
    {
        ConfigStore.Result = false;

        IntPtr acknowledgement = EnableRunningInstance();

        Assert.Multiple(() =>
        {
            Assert.That(acknowledgement, Is.EqualTo(IntPtr.Zero));
            Assert.That(App.Config.Enabled, Is.True);
            Assert.That(Overlays.ApplyCalls, Is.EqualTo(1));
            Assert.That(MonitorCatalog.Calls, Is.EqualTo(1));
        });

        ConfigStore.Result = true;
        Assert.That(App.SaveConfig(), Is.True);
        Assert.That(App.SaveConfig(), Is.True);
        Assert.That(ConfigStore.Calls, Is.EqualTo(2));
    }

    [Test]
    public void SuccessfulEnableSaveAcknowledgesRequest()
    {
        Assert.That(EnableRunningInstance(), Is.EqualTo((IntPtr)1));
        Assert.That(App.Config.Enabled, Is.True);
    }

    [Test]
    public void SliderChangesSaveOnlyWhenTrackingEnds()
    {
        Assert.That(App.ChangeConfig(config => config.Radius = 30, persist: false), Is.True);
        Assert.That(ConfigStore.Calls, Is.Zero);

        Assert.That(App.SaveConfig(), Is.True);
        Assert.That(ConfigStore.Calls, Is.EqualTo(1));
        Assert.That(App.Config.Radius, Is.EqualTo(30));
    }

    [Test]
    public void StartupRegistrationFailureRestoresPreviousSetting()
    {
        StartupRegistration.Fail = true;

        bool result = App.ChangeConfig(config => config.StartWithWindows = false);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(App.Config.StartWithWindows, Is.True);
            Assert.That(App.StartupRegistrationFailed, Is.True);
            Assert.That(Log.Errors, Is.EqualTo(1));
        });
    }

    [Test]
    public void ReincludingMonitorRefreshesMonitorInformation()
    {
        App.Config.Enabled = true;
        App.Config.ExcludedMonitors.Add("monitor");

        Assert.That(App.ChangeConfig(config => config.ExcludedMonitors.Remove("monitor")), Is.True);
        Assert.That(MonitorCatalog.Calls, Is.EqualTo(1));
    }

    [Test]
    public void ChangesWhileDisabledRefreshMonitorsWhenEnabled()
    {
        Assert.That(App.ChangeConfig(config => config.ExcludedMonitors.Add("monitor")), Is.True);
        Assert.That(MonitorCatalog.Calls, Is.Zero);

        Assert.That(App.ChangeConfig(config => config.Enabled = true), Is.True);
        Assert.That(MonitorCatalog.Calls, Is.EqualTo(1));
    }

    [TestCase(true, false)]
    [TestCase(false, true)]
    [TestCase(true, true)]
    public void UninstallAttemptsBothCleanupActionsAndReportsFailure(bool startupFails, bool stopFails)
    {
        StartupRegistration.Fail = startupFails;
        ControlMessages.StopFails = stopFails;
        MethodInfo uninstall = typeof(Program).GetMethod("Uninstall", BindingFlags.NonPublic | BindingFlags.Static)!;

        int result = (int)uninstall.Invoke(null, null)!;

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(1));
            Assert.That(StartupRegistration.Calls, Is.EqualTo(1));
            Assert.That(ControlMessages.StopCalls, Is.EqualTo(1));
            Assert.That(Log.Errors, Is.EqualTo((startupFails ? 1 : 0) + (stopFails ? 1 : 0)));
        });
    }

    [Test]
    public void UninstallReturnsSuccessWhenBothCleanupActionsSucceed()
    {
        MethodInfo uninstall = typeof(Program).GetMethod("Uninstall", BindingFlags.NonPublic | BindingFlags.Static)!;

        Assert.That((int)uninstall.Invoke(null, null)!, Is.Zero);
        Assert.That(StartupRegistration.Calls, Is.EqualTo(1));
        Assert.That(ControlMessages.StopCalls, Is.EqualTo(1));
    }

    private static IntPtr EnableRunningInstance()
    {
        MethodInfo handler = typeof(App).GetMethod("HandleMainMessage", BindingFlags.NonPublic | BindingFlags.Static)!;
        return (IntPtr)handler.Invoke(null, [IntPtr.Zero, ControlMessages.EnableRequested, IntPtr.Zero, IntPtr.Zero])!;
    }
}
