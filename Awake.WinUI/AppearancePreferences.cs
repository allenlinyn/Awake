using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Awake.Modern;

internal enum BackdropMaterial { Mica, MicaAlt, Acrylic, Solid }
internal enum ColorTone { System, Light, Dark }

internal sealed record AppearancePreferences(
    BackdropMaterial Material = BackdropMaterial.Mica,
    ColorTone Tone = ColorTone.System,
    AppLanguage Language = AppLanguage.System)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

#if DEBUG
    private static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Awake.Debug", "appearance.json");
#else
    private static string SettingsPath => Path.Combine(AppContext.BaseDirectory, "Data", "appearance.json");
#endif
    private static string FallbackPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Awake", "appearance.json");

    public static AppearancePreferences Load()
    {
        try
        {
            string path = File.Exists(SettingsPath) ? SettingsPath : FallbackPath;
            if (!File.Exists(path)) return new();
            var value = JsonSerializer.Deserialize<AppearancePreferences>(File.ReadAllText(path), Options);
            return value is not null && Enum.IsDefined(value.Material) && Enum.IsDefined(value.Tone) &&
                Enum.IsDefined(value.Language) ? value : new();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            System.Diagnostics.Trace.WriteLine(ex);
            return new();
        }
    }

    public bool Save()
    {
        return TrySave(SettingsPath) || TrySave(FallbackPath);
    }

    private bool TrySave(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(this, Options));
            File.Move(temporary, path, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            System.Diagnostics.Trace.WriteLine(ex);
            return false;
        }
    }
}
