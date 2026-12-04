using System.IO;

namespace FPSMonitor;

/// <summary>
/// Clears what the app left under its old name, FPSMonitor: moves %APPDATA%\FPSMonitor (settings, error log) into
/// %APPDATA%\PeekFPS, replaces the "FPSMonitor" startup task with the PeekFPS one and stops ETW sessions left
/// under the old names. Every step finds nothing to do once it is done, so this runs on every start
/// (and once from the installer, so start with Windows keeps working before the app is opened).
/// </summary>
public static class Migration
{
    public const string OldName = "FPSMonitor";
    public static readonly string[] OldSessions = ["FPSMonitor", "FPSMonitorSelfTest"];

    public static void Run() =>
        Run(Path.Combine(Settings.AppData, OldName), Settings.Dir, Autostart.Schtasks, () => Autostart.Set(true), EtwSession.Stop);

    /// <param name="schtasks">Runs schtasks.exe with these arguments and returns its exit code; tests pass a fake.</param>
    /// <param name="enableTask">Creates the startup task under the new name.</param>
    public static void Run(string oldDir, string newDir, Func<string, int> schtasks, Action enableTask, Action<string> stopSession)
    {
        try { MoveData(oldDir, newDir); }
        catch (Exception ex) { Log.Error(ex, "migration"); }
        try
        {
            // The old task is deleted only once the new one exists, so a failure is retried on the next start.
            if (schtasks($"/query /tn {OldName}") == 0)
            {
                enableTask();
                schtasks($"/delete /f /tn {OldName}");
            }
        }
        catch (Exception ex) { Log.Error(ex, "migration"); }
        foreach (var session in OldSessions) stopSession(session);
    }

    /// <summary>Moves each file of oldDir that newDir does not have yet, then deletes oldDir.</summary>
    public static void MoveData(string oldDir, string newDir)
    {
        if (!Directory.Exists(oldDir)) return;
        Directory.CreateDirectory(newDir);
        foreach (var file in Directory.GetFiles(oldDir))
        {
            var to = Path.Combine(newDir, Path.GetFileName(file));
            if (!File.Exists(to)) File.Move(file, to);
        }
        Directory.Delete(oldDir, recursive: true);
    }
}
