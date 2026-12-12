using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace HandTrackerOverrideBridge;

internal static class DiagnosticReportWriter
{
    public static void CreateArchive(string archivePath, string sessionHistory, Version? appVersion)
    {
        var steamRoot = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam")?.GetValue("SteamPath") as string;
        if (string.IsNullOrWhiteSpace(steamRoot)) steamRoot = @"C:\Program Files (x86)\Steam";
        steamRoot = steamRoot.Replace('/', '\\');
        var steamVrRoot = Path.Combine(steamRoot, "steamapps", "common", "SteamVR");
        var configPath = Path.Combine(steamRoot, "config", "steamvr.vrsettings");
        var logDirectory = Path.Combine(steamRoot, "logs");
        var reportInfo = new StringBuilder()
            .AppendLine("TeTora Link diagnostic report")
            .AppendLine($"Created: {DateTimeOffset.Now:O}")
            .AppendLine($"App version: {appVersion}")
            .AppendLine($"Windows: {Environment.OSVersion}")
            .AppendLine($"Architecture: {RuntimeInformation.OSArchitecture}")
            .AppendLine($"Steam root: {steamRoot}")
            .AppendLine($"SteamVR root: {steamVrRoot}")
            .AppendLine($"SteamVR settings included: {File.Exists(configPath)}")
            .AppendLine($"SteamVR log directory: {logDirectory}")
            .AppendLine("The archive may contain Windows user names, device serials, and personal SteamVR configuration. Review it before sharing.")
            .ToString();

        var destinationDirectory = Path.GetDirectoryName(archivePath)!;
        var temporaryPath = Path.Combine(destinationDirectory, $".{Path.GetFileName(archivePath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            using (var file = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            using (var archive = new ZipArchive(file, ZipArchiveMode.Create))
            {
                AddTextEntry(archive, "report-info.txt", reportInfo);
                AddTextEntry(archive, "app-history.txt", sessionHistory);
                AddFileEntry(archive, configPath, "steamvr/steamvr.vrsettings", 4 * 1024 * 1024);

                if (Directory.Exists(logDirectory))
                {
                    var logs = Directory.GetFiles(logDirectory, "vrserver*.txt")
                        .Select(path => new FileInfo(path))
                        .OrderByDescending(info => info.LastWriteTimeUtc)
                        .Take(5);
                    foreach (var log in logs)
                        AddFileEntry(archive, log.FullName, $"steamvr/logs/{Path.GetFileName(log.FullName)}", 8 * 1024 * 1024);
                }
            }
            File.Move(temporaryPath, archivePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
        }
    }

    private static void AddTextEntry(ZipArchive archive, string name, string content)
    {
        var entry = archive.CreateEntry(name, CompressionLevel.Optimal);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private static void AddFileEntry(ZipArchive archive, string sourcePath, string entryName, int maxBytes)
    {
        if (!File.Exists(sourcePath)) return;
        var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
        using var input = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var output = entry.Open();
        var buffer = new byte[64 * 1024];
        var remaining = maxBytes;
        while (remaining > 0)
        {
            var read = input.Read(buffer, 0, Math.Min(buffer.Length, remaining));
            if (read == 0) break;
            output.Write(buffer, 0, read);
            remaining -= read;
        }
    }
}
