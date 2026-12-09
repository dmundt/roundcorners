namespace RoundCorners.Core;

public enum Corner
{
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight,
}

/// <summary>Rectangle in physical screen pixels (right/bottom exclusive).</summary>
public readonly record struct PixelRect(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left;

    public int Height => Bottom - Top;
}

/// <param name="Id">Stable monitor identifier (device interface path, or GDI device name as fallback).</param>
/// <param name="DeviceName">GDI device name, e.g. \\.\DISPLAY1.</param>
/// <param name="Bounds">Full monitor rectangle in physical pixels.</param>
/// <param name="Dpi">Effective DPI of the monitor (96 = 100%).</param>
/// <param name="IsPrimary">Whether this is the primary monitor.</param>
public readonly record struct MonitorInfo(string Id, string DeviceName, PixelRect Bounds, uint Dpi, bool IsPrimary)
{
    /// <summary>Monitor name reported by Windows, when available.</summary>
    public string? FriendlyName { get; init; }
}

public readonly record struct CornerPlacement(Corner Corner, PixelRect Bounds);

/// <summary>Computes where the corner masks go.</summary>
public static class CornerLayout
{
    /// <summary>Converts a radius at 100% scaling to physical pixels for a monitor.</summary>
    public static int ScaleRadius(int radius, uint dpi, PixelRect monitor)
    {
        double scale = (dpi == 0 ? 96 : dpi) / 96.0;
        int scaled = (int)Math.Round(radius * scale, MidpointRounding.AwayFromZero);
        int max = Math.Max(1, Math.Min(monitor.Width, monitor.Height) / 2);
        return Math.Clamp(scaled, 1, max);
    }

    public static List<CornerPlacement> Plan(AppConfig config, IEnumerable<MonitorInfo> monitors)
    {
        var result = new List<CornerPlacement>();
        if (!config.Enabled)
        {
            return result;
        }

        foreach (MonitorInfo monitor in monitors)
        {
            PixelRect b = monitor.Bounds;
            if (b.Width <= 0 || b.Height <= 0 || config.ExcludedMonitors.Contains(monitor.Id))
            {
                continue;
            }

            int r = ScaleRadius(config.Radius, monitor.Dpi, b);
            result.Add(new(Corner.TopLeft, new(b.Left, b.Top, b.Left + r, b.Top + r)));
            result.Add(new(Corner.TopRight, new(b.Right - r, b.Top, b.Right, b.Top + r)));
            result.Add(new(Corner.BottomLeft, new(b.Left, b.Bottom - r, b.Left + r, b.Bottom)));
            result.Add(new(Corner.BottomRight, new(b.Right - r, b.Bottom - r, b.Right, b.Bottom)));
        }

        return result;
    }
}
