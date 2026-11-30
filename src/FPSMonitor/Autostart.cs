using System.Diagnostics;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.Text;

namespace FPSMonitor;

/// <summary>
/// Start with Windows through a logon scheduled task: it runs elevated without a UAC prompt
/// (a Run registry key would prompt every logon).
/// </summary>
public static class Autostart
{
    const string TaskName = "FPSMonitor";

    public static bool Enabled => Schtasks($"/query /tn {TaskName}") == 0;

    public static void Set(bool on)
    {
        if (!on) { Schtasks($"/delete /f /tn {TaskName}"); return; }
        var xml = Path.Combine(Path.GetTempPath(), "FPSMonitor-task.xml");
        File.WriteAllText(xml, TaskXml(Environment.ProcessPath!, WindowsIdentity.GetCurrent().Name), Encoding.Unicode);
        try
        {
            if (Schtasks($"/create /f /tn {TaskName} /xml \"{xml}\"") != 0)
                throw new InvalidOperationException("Zamanlanmış görev oluşturulamadı.");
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

    static int Schtasks(string args)
    {
        using var p = Process.Start(new ProcessStartInfo("schtasks.exe", args)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
        })!;
        p.StandardOutput.ReadToEnd();
        p.StandardError.ReadToEnd();
        p.WaitForExit();
        return p.ExitCode;
    }
}
