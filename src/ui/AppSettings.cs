using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HandTrackerOverrideBridge;

internal static class AppSettings
{
    private const string Prompt = "showRestartPrompt";
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TeToraLink");
    private static readonly string Store = Path.Combine(Folder, "settings.json");

    private static JsonObject Read() => File.Exists(Store)
        ? JsonNode.Parse(File.ReadAllText(Store))?.AsObject() ?? new JsonObject()
        : new JsonObject();

    public static bool LoadRestartPrompt()
    {
        try { return Read()[Prompt]?.GetValue<bool>() ?? true; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
        {
            return true;
        }
    }

    public static string LoadLanguage()
    {
        try
        {
            var value = Read()["language"]?.GetValue<string>();
            return value is "ja" or "en" ? value : "system";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
        {
            return "system";
        }
    }

    public static void Save(bool enabled, string language)
    {
        Directory.CreateDirectory(Folder);
        var settings = Read();
        settings[Prompt] = enabled;
        settings["language"] = language;
        var temp = Path.Combine(Folder, Path.GetRandomFileName());
        try
        {
            File.WriteAllText(temp, settings.ToJsonString());
            File.Move(temp, Store, overwrite: true);
        }
        finally { File.Delete(temp); }
    }
}
