using System.Text.Json;
using System.Text.Json.Serialization;

namespace RoundCorners.Core;

/// <summary>Loads and saves <see cref="AppConfig"/> as a single JSON file.</summary>
public static class ConfigStore
{
    public static string DirectoryPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RoundCorners");

    public static string FilePath { get; } = Path.Combine(DirectoryPath, "config.json");

    public static AppConfig Load() => Load(FilePath);

    public static AppConfig Load(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                return new AppConfig();
            }

            string json = File.ReadAllText(path);
            return (JsonSerializer.Deserialize(json, ConfigJsonContext.Default.AppConfig) ?? new AppConfig()).Normalize();
        }
        catch (JsonException ex)
        {
            Log.Error($"Configuration file '{path}' is invalid; using defaults", ex);
            TryBackup(path);
            return new AppConfig();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Error($"Cannot read configuration file '{path}'; using defaults", ex);
            return new AppConfig();
        }
    }

    public static bool Save(AppConfig config) => Save(config, FilePath);

    public static bool Save(AppConfig config, string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(config, ConfigJsonContext.Default.AppConfig));
            File.Move(temp, path, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Error($"Cannot write configuration file '{path}'", ex);
            return false;
        }
    }

    private static void TryBackup(string path)
    {
        try
        {
            File.Copy(path, path + ".invalid", overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn($"Cannot back up invalid configuration file: {ex.Message}");
        }
    }
}

[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true)]
[JsonSerializable(typeof(AppConfig))]
internal sealed partial class ConfigJsonContext : JsonSerializerContext;
