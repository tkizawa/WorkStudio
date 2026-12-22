using System.Text.Encodings.Web;
using System.Text.Json;
using Windows.Graphics;

namespace WorkStudio.Services;

internal sealed class WindowSettingsService
{
    private readonly string path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WorkStudio", "settings.json");
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public RectInt32? Load()
    {
        if (!File.Exists(path)) return null;
        var settings = JsonSerializer.Deserialize<WindowSettings>(File.ReadAllText(path), Options)
            ?? throw new InvalidDataException("Invalid window settings.");
        if (settings.Width < 400 || settings.Height < 300) throw new InvalidDataException("Invalid window size.");
        return new RectInt32(settings.X, settings.Y, settings.Width, settings.Height);
    }

    public string? LoadLastOpenedPath()
    {
        if (!File.Exists(path)) return null;
        var settings = JsonSerializer.Deserialize<WindowSettings>(File.ReadAllText(path), Options)
            ?? throw new InvalidDataException("Invalid window settings.");
        return settings.LastOpenedPath;
    }

    public void Save(RectInt32 bounds, string? lastOpenedPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(
            new WindowSettings(bounds.X, bounds.Y, bounds.Width, bounds.Height, lastOpenedPath), Options));
    }

    private sealed record WindowSettings(int X, int Y, int Width, int Height, string? LastOpenedPath = null);
}
