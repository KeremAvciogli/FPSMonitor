using System.Diagnostics;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace FPSMonitor;

/// <summary>
/// Start with Windows through a logon scheduled task: it runs elevated without a UAC prompt
/// (a Run registry key would prompt every logon).
/// </summary>
public static class Autostart
{
    const string TaskName = "PeekFPS";

    public static bool Enabled => Schtasks($"/query /tn {TaskName}") == 0;

    /// <summary>The exe the startup task starts, "" when it cannot be read, null when there is no task.</summary>
    public static string? Command(string task = TaskName) => Schtasks($"/query /tn {task} /xml", out var xml) == 0 ? CommandOf(xml) : null;

    public static string CommandOf(string taskXml)
    {
        try
        {
            var doc = XDocument.Parse(taskXml);
            return doc.Descendants(doc.Root!.Name.Namespace + "Command").FirstOrDefault()?.Value.Trim('"') ?? "";
        }
        catch (XmlException) { return ""; }
    }

    /// <summary>
    /// True when a task exists and the exe it starts is gone (the app was moved, or an update replaced FPSMonitor.exe):
    /// only then may this exe take the task over. A task that starts an existing exe belongs to that copy, so starting
    /// another copy (a test build, a portable one) never moves the user's start with Windows to itself.
    /// </summary>
    public static bool Stale(string? command) => command != null && !File.Exists(command);

    public static void Set(bool on)
    {
        if (!on) { Schtasks($"/delete /f /tn {TaskName}"); return; }
        var xml = Path.Combine(Path.GetTempPath(), "PeekFPS-task.xml");
        File.WriteAllText(xml, TaskXml(Environment.ProcessPath!, WindowsIdentity.GetCurrent().Name), Encoding.Unicode);
        try
        {
            if (Schtasks($"/create /f /tn {TaskName} /xml \"{xml}\"") != 0)
                throw new InvalidOperationException(Lang.Current["Err_Autostart"]);
        }
        finally { File.Delete(xml); }
    }

    /// <summary>Defaults would skip the task on battery and kill the app after 72 hours; both are turned off here.</summary>
    public static string TaskXml(string exePath, string user) => $"""
        <?xml version="1.0" encoding="UTF-16"?>
        <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
          <Triggers><LogonTrigger><Enabled>true</Enabled><UserId>{SecurityElement.Escape(user)}</UserId></LogonTrigger></Triggers>
          <Principals>
            <Principal id="Author">
              <UserId>{SecurityElement.Escape(user)}</UserId>
              <LogonType>InteractiveToken</LogonType>
              <RunLevel>HighestAvailable</RunLevel>
            </Principal>
          </Principals>
          <Settings>
            <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
            <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
            <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
            <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
          </Settings>
          <Actions Context="Author">
            <Exec><Command>{SecurityElement.Escape(exePath)}</Command><Arguments>--tray</Arguments></Exec>
          </Actions>
        </Task>
        """;

    internal static int Schtasks(string args) => Schtasks(args, out _);

    static int Schtasks(string args, out string output)
    {
        using var p = Process.Start(new ProcessStartInfo("schtasks.exe", args)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
        })!;
        output = p.StandardOutput.ReadToEnd();
        p.StandardError.ReadToEnd();
        p.WaitForExit();
        return p.ExitCode;
    }
}
