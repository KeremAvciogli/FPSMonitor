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
        Run(Path.Combine(Settings.AppData, OldName), Settings.Dir, () => Autostart.Command(OldName), () =>
        {
            Autostart.Set(true); // throws on failure, so the old task stays and the next start tries again
            Autostart.Schtasks($"/delete /f /tn {OldName}");
        }, EtwSession.Stop);

    /// <param name="oldTaskCommand">The exe the FPSMonitor startup task starts, null when there is no such task.</param>
    /// <param name="moveTask">Creates the PeekFPS startup task for this exe and deletes the FPSMonitor one.</param>
    public static void Run(string oldDir, string newDir, Func<string?> oldTaskCommand, Action moveTask, Action<string> stopSession)
    {
        try { MoveData(oldDir, newDir); }
        catch (Exception ex) { Log.Error(ex, "migration"); }
        try
        {
            // Only once the update has deleted FPSMonitor.exe: while it exists the task is the old app's, and a test
            // build or portable copy started meanwhile must not take the user's start with Windows.
            if (Autostart.Stale(oldTaskCommand())) moveTask();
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
