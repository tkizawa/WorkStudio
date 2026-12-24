using System.Text.Encodings.Web;
using System.Text.Json;
using Windows.Graphics;

namespace WorkStudio.Services;

internal sealed class WindowSettingsService
{
    private static readonly string LocalAppData =
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    private static readonly string SettingsPath = Path.Combine(LocalAppData, Strings.AppName, "settings.json");
    private static readonly string LegacySettingsPath = Path.Combine(LocalAppData, "WorkStudio", "settings.json");
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public (RectInt32 Bounds, string? LastOpenedPath, bool WrapText)? Load()
    {
        var source = File.Exists(SettingsPath) ? SettingsPath : LegacySettingsPath;
        if (!File.Exists(source)) return null;
        var settings = JsonSerializer.Deserialize<WindowSettings>(File.ReadAllText(source), Options)
            ?? throw new InvalidDataException("Invalid window settings.");
        if (settings.Width < 400 || settings.Height < 300) throw new InvalidDataException("Invalid window size.");
        return (new RectInt32(settings.X, settings.Y, settings.Width, settings.Height),
            settings.LastOpenedPath, settings.WrapText);
    }

    public void Save(RectInt32 bounds, string? lastOpenedPath, bool wrapText)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(
            new WindowSettings(bounds.X, bounds.Y, bounds.Width, bounds.Height, lastOpenedPath, wrapText), Options));
    }

    private sealed record WindowSettings(int X, int Y, int Width, int Height, string? LastOpenedPath = null,
        bool WrapText = false);
}
