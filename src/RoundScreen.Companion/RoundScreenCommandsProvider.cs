using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using RoundScreen.Core;
using System.ComponentModel;

namespace RoundScreen.Companion;

public partial class RoundScreenCommandsProvider : CommandProvider
{
    private readonly ICommandItem[] _commands;

    public RoundScreenCommandsProvider()
    {
        DisplayName = "RoundScreen";
        Id = "com.dmundt.roundscreen.commands";
        _commands =
        [
            new CommandItem(new RoundScreenCommand("Start RoundScreen", RoundScreenControl.Start))
            {
                Title = "Start RoundScreen",
                Subtitle = "Enable and start the overlay",
            },
            new CommandItem(new RoundScreenCommand("Stop RoundScreen", RoundScreenControl.Stop))
            {
                Title = "Stop RoundScreen",
                Subtitle = "Close the background overlay process",
            },
            new CommandItem(new RoundScreenCommand("Configure RoundScreen", RoundScreenControl.Configure))
            {
                Title = "Configure RoundScreen",
                Subtitle = "Change radius, color, monitors, and startup",
            },
        ];
    }

    public override ICommandItem[] TopLevelCommands() => _commands;
}

internal sealed partial class RoundScreenCommand(string name, Action action) : InvokableCommand
{
    public override string Name => name;

    public override IconInfo Icon => new("\uE713");

    public override ICommandResult Invoke()
    {
        try
        {
            action();
            return CommandResult.Hide();
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or TimeoutException or IOException or UnauthorizedAccessException)
        {
            Log.Error($"Command '{Name}' failed", ex);
            return CommandResult.ShowToast($"RoundScreen: {ex.Message}");
        }
    }
}
