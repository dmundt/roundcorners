using System.Reflection;
using NUnit.Framework;
using RoundCorners;
using RoundCorners.Core;

namespace RoundCorners.Tests;

[NonParallelizable]
public sealed class AppBehaviorTests
{
    [SetUp]
    public void SetUp()
    {
        ConfigStore.Result = true;
        App.SaveConfig();
        ConfigStore.Calls = 0;
        ConfigStore.SavedRadii.Clear();
        App.Config.Enabled = false;
        App.Config.Radius = AppConfig.DefaultRadius;
        App.Config.Color = AppConfig.DefaultColor;
        App.Config.StartWithWindows = true;
        App.Config.ExcludedMonitors.Clear();
        StartupRegistration.Fail = false;
        StartupRegistration.Calls = 0;
        ControlMessages.StopFails = false;
        ControlMessages.StopCalls = 0;
        ControlMessages.ShowSettingsCalls = 0;
        ControlMessages.EnableCalls = 0;
        MonitorCatalog.Calls = 0;
        Overlays.ApplyCalls = 0;
        SettingsWindow.ShowCalls = 0;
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
    public void StartupRegistrationCanBeRetriedAfterFailure()
    {
        StartupRegistration.Fail = true;
        Assert.That(App.ChangeConfig(config => config.StartWithWindows = false), Is.False);

        StartupRegistration.Fail = false;
        Assert.That(App.ChangeConfig(config => config.StartWithWindows = false), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(App.Config.StartWithWindows, Is.False);
            Assert.That(App.StartupRegistrationFailed, Is.False);
            Assert.That(StartupRegistration.Calls, Is.EqualTo(2));
        });
    }

    [Test]
    public void FailedSaveIsRetriedWithTheLatestNormalizedSettings()
    {
        ConfigStore.Result = false;
        Assert.That(App.ChangeConfig(config => config.Radius = 500), Is.False);
        Assert.That(App.Config.Radius, Is.EqualTo(AppConfig.MaxRadius));

        ConfigStore.Result = true;
        Assert.That(App.ChangeConfig(config => config.Radius = 30), Is.True);
        Assert.That(App.SaveConfig(), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(App.Config.Radius, Is.EqualTo(30));
            Assert.That(ConfigStore.Calls, Is.EqualTo(2));
            Assert.That(ConfigStore.SavedRadii, Is.EqualTo(new[] { AppConfig.MaxRadius, 30 }));
            Assert.That(Overlays.ApplyCalls, Is.EqualTo(2));
        });
    }

    [Test]
    public void EditingAppearanceWhileEnabledDoesNotReenumerateMonitors()
    {
        App.Config.Enabled = true;

        Assert.That(App.ChangeConfig(config => config.Color = "#aabbcc"), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(App.Config.Color, Is.EqualTo("#AABBCC"));
            Assert.That(MonitorCatalog.Calls, Is.Zero);
            Assert.That(Overlays.ApplyCalls, Is.EqualTo(1));
            Assert.That(ConfigStore.Calls, Is.EqualTo(1));
        });
    }

    [Test]
    public void UnknownCommandFailsWithoutStoppingOrChangingStartup()
    {
        MethodInfo run = typeof(Program).GetMethod("Run", BindingFlags.NonPublic | BindingFlags.Static)!;

        int result = (int)run.Invoke(null, [new[] { "--unknown" }])!;

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(1));
            Assert.That(ControlMessages.StopCalls, Is.Zero);
            Assert.That(StartupRegistration.Calls, Is.Zero);
            Assert.That(Log.Errors, Is.EqualTo(1));
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public void RestartDoesNotForwardToAnAlreadyRunningInstance(bool enabled)
    {
        App.Config.Enabled = enabled;
        using var mutex = new Mutex();
        using var owned = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var owner = new Thread(() =>
        {
            mutex.WaitOne();
            owned.Set();
            release.Wait();
            mutex.ReleaseMutex();
        });
        owner.Start();
        try
        {
            Assert.That(owned.Wait(TimeSpan.FromSeconds(5)), Is.True);
            MethodInfo forward = typeof(Program).GetMethod("ForwardOrAcquire", BindingFlags.NonPublic | BindingFlags.Static)!;

            bool acquired = (bool)forward.Invoke(null, [mutex, false, true])!;

            Assert.Multiple(() =>
            {
                Assert.That(acquired, Is.False);
                Assert.That(ControlMessages.ShowSettingsCalls, Is.Zero);
                Assert.That(ControlMessages.EnableCalls, Is.Zero);
                Assert.That(App.Config.Enabled, Is.EqualTo(enabled));
            });
        }
        finally
        {
            release.Set();
            owner.Join();
        }
    }

    [Test]
    public void RestartAcquiresAReleasedInstanceMutex()
    {
        using var mutex = new Mutex();
        MethodInfo forward = typeof(Program).GetMethod("ForwardOrAcquire", BindingFlags.NonPublic | BindingFlags.Static)!;

        bool acquired = (bool)forward.Invoke(null, [mutex, false, true])!;

        Assert.That(acquired, Is.True);
        mutex.ReleaseMutex();
    }

    [TestCase(false, 0)]
    [TestCase(true, 1)]
    public void StopCommandReportsWhetherTheRunningInstanceStopped(bool stopFails, int expected)
    {
        ControlMessages.StopFails = stopFails;
        MethodInfo run = typeof(Program).GetMethod("Run", BindingFlags.NonPublic | BindingFlags.Static)!;

        int result = (int)run.Invoke(null, [new[] { "--STOP" }])!;

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(expected));
            Assert.That(ControlMessages.StopCalls, Is.EqualTo(1));
            Assert.That(StartupRegistration.Calls, Is.Zero);
            Assert.That(Log.Errors, Is.EqualTo(stopFails ? 1 : 0));
        });
    }

    [Test]
    public void SettingsRequestOpensSettingsWithoutChangingConfiguration()
    {
        MethodInfo handler = typeof(App).GetMethod("HandleMainMessage", BindingFlags.NonPublic | BindingFlags.Static)!;

        handler.Invoke(null, [IntPtr.Zero, ControlMessages.ShowSettingsRequested, IntPtr.Zero, IntPtr.Zero]);

        Assert.Multiple(() =>
        {
            Assert.That(SettingsWindow.ShowCalls, Is.EqualTo(1));
            Assert.That(ConfigStore.Calls, Is.Zero);
            Assert.That(MonitorCatalog.Calls, Is.Zero);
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
