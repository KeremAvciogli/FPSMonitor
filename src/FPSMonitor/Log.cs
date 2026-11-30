using System.IO;

namespace FPSMonitor;

/// <summary>Appends unexpected errors to %APPDATA%\FPSMonitor\error.log so testers can send it.</summary>
public static class Log
{
    public static string Path { get; set; } = // settable so tests do not write to the real log
        System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FPSMonitor", "error.log");

    const long MaxBytes = 1_000_000;

    public static void Error(Exception ex, string where)
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            if (File.Exists(Path) && new FileInfo(Path).Length > MaxBytes) File.Delete(Path); // never grow without bound
            var version = typeof(Log).Assembly.GetName().Version?.ToString(3);
            File.AppendAllText(Path, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] v{version} {where} | {Environment.OSVersion}{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}");
        }
        catch { } // logging must never crash the app
    }
}
