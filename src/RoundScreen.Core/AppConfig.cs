using System.Globalization;
using System.Text.Json.Serialization;

namespace RoundScreen.Core;

/// <summary>User settings persisted to %LOCALAPPDATA%\RoundScreen\config.json.</summary>
public sealed class AppConfig
{
    public const int MinRadius = 5;
    public const int MaxRadius = 100;
    public const int DefaultRadius = 24;
    public const string DefaultColor = "#000000";

    public bool Enabled { get; set; } = true;

    /// <summary>Corner radius in pixels at 100% display scaling.</summary>
    public int Radius { get; set; } = DefaultRadius;

    public bool StartWithWindows { get; set; } = true;

    /// <summary>Corner color as #RRGGBB.</summary>
    public string Color { get; set; } = DefaultColor;

    /// <summary>Last known executable path; used by external controls to start the overlay.</summary>
    public string ExecutablePath { get; set; } = string.Empty;

    /// <summary>Monitor IDs on which no corners are drawn. New monitors are included by default.</summary>
    public List<string> ExcludedMonitors { get; set; } = [];

    /// <summary>Corner color as 0xRRGGBB.</summary>
    [JsonIgnore]
    public uint ColorRgb => TryParseColor(Color, out uint rgb) ? rgb : 0;

    /// <summary>Clamps and repairs values loaded from disk or edited by the user.</summary>
    public AppConfig Normalize()
    {
        Radius = Math.Clamp(Radius, MinRadius, MaxRadius);
        Color = TryParseColor(Color, out uint rgb) ? FormatColor(rgb) : DefaultColor;
        ExcludedMonitors = (ExcludedMonitors ?? [])
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        return this;
    }

    public static bool TryParseColor(string? value, out uint rgb)
    {
        rgb = 0;
        return value is { Length: 7 } && value[0] == '#'
            && uint.TryParse(value.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out rgb);
    }

    public static string FormatColor(uint rgb) =>
        "#" + (rgb & 0xFFFFFF).ToString("X6", CultureInfo.InvariantCulture);
}
