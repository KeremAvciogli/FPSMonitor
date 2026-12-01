using System.IO;

namespace FPSMonitor;

/// <summary>Appends unexpected errors to %APPDATA%\FPSMonitor\error.log so testers can send it.</summary>
public static class Log
{
    public static string Path { get; set; } = // settable so tests do not write to the real log
        System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FPSMonitor", "error.log");

    const long MaxBytes = 1_000_000;

    public static void Error(Exception ex, string where) => Error(ex.ToString(), where);

    public static void Error(string message, string where)
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            if (File.Exists(Path) && new FileInfo(Path).Length > MaxBytes) File.Delete(Path); // never grow without bound
            var version = typeof(Log).Assembly.GetName().Version?.ToString(3);
            File.AppendAllText(Path, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] v{version} {where} | {Environment.OSVersion}{Environment.NewLine}{message}{Environment.NewLine}{Environment.NewLine}");
        }
        catch { } // logging must never crash the app
    }
}

/// <summary>Remembers errors already shown to the user, so one that repeats every tick is reported once per session.</summary>
public sealed class ErrorNotifier
{
    readonly HashSet<string> seen = [];

    public bool IsNew(Exception ex) => seen.Add(ex.GetType().FullName + ": " + ex.Message);
}
