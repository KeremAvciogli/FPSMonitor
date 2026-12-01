using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace FPSMonitor;

public enum PawnIoState { NotInstalled, UpToDate, Outdated, Unknown }

public enum PawnIoResult { Ok, RestartNeeded, Failed }

/// <summary>What the system says about PawnIO. <see cref="DriverFileVersion"/> is read only when needed.</summary>
public sealed record PawnIoProbe(bool UninstallKey, string? DisplayVersion, bool Service, Func<string?> DriverFileVersion);

public sealed record PawnIoStatus(PawnIoState State, Version? Version, string Source);

/// <summary>
/// Finds the installed PawnIO version. Versions before 2.1.0 do not work together with FACEIT.
/// The installer's DisplayVersion is read first: it is what the installer itself recorded and what winget compares.
/// The driver file is only the fallback, because Windows can keep an older PawnIO.sys in the driver store.
/// </summary>
public static class PawnIo
{
    public static readonly Version Minimum = new(2, 1, 0);

    public static PawnIoStatus Detect(PawnIoProbe p)
    {
        if (!p.UninstallKey && !p.Service) return new(PawnIoState.NotInstalled, null, "");
        if (Parse(p.DisplayVersion) is { } v) return new(Classify(v), v, "Uninstall DisplayVersion");
        if (p.Service && Parse(p.DriverFileVersion()) is { } d) return new(Classify(d), d, "PawnIO.sys");
        return new(PawnIoState.Unknown, null, "");
    }

    /// <summary>
    /// Which prompt the settings window shows: install when PawnIO is missing and CPU temperature can't be read,
    /// update when it is older than 2.1.0, nothing when it is current or its version is unknown.
    /// </summary>
    public static PawnIoState? Offer(PawnIoState state, bool cpuTempMissing) => state switch
    {
        PawnIoState.NotInstalled when cpuTempMissing => PawnIoState.NotInstalled,
        PawnIoState.Outdated => PawnIoState.Outdated,
        _ => null,
    };

    static PawnIoState Classify(Version v) => v >= Minimum ? PawnIoState.UpToDate : PawnIoState.Outdated;

    /// <summary>winget's APPINSTALLER_CLI_ERROR_INSTALL_REBOOT_REQUIRED_TO_FINISH: installed, active after a restart.</summary>
    public const int RebootRequiredToFinish = unchecked((int)0x8A150109);

    /// <summary>winget's APPINSTALLER_CLI_ERROR_INSTALL_REBOOT_INITIATED: installed, the installer restarts the PC to finish.</summary>
    public const int RebootInitiated = unchecked((int)0x8A15010B);

    public static PawnIoResult Result(int wingetExitCode) => wingetExitCode switch
    {
        0 => PawnIoResult.Ok,
        RebootRequiredToFinish or RebootInitiated => PawnIoResult.RestartNeeded,
        _ => PawnIoResult.Failed,
    };

    /// <summary>
    /// The sensors keep the PawnIO driver open, so the installer could not replace it:
    /// close them first, run winget, then reopen them whatever winget returned.
    /// </summary>
    public static PawnIoResult Update(Action closeSensors, Func<int> winget, Action reopenSensors)
    {
        closeSensors();
        var result = Result(winget());
        reopenSensors();
        return result;
    }

    /// <summary>"2.2.0.0", "2.0.1" and "2.1" all compare as major.minor.build.</summary>
    public static Version? Parse(string? s) =>
        Version.TryParse(s?.Trim(), out var v) ? new Version(v.Major, v.Minor, Math.Max(v.Build, 0)) : null;

    public static PawnIoProbe Probe()
    {
        using var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var un = hklm.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\PawnIO");
        using var svc = hklm.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\PawnIO");
        var image = svc?.GetValue("ImagePath") as string;
        return new(un != null, un?.GetValue("DisplayVersion") as string, svc != null, () => FileVersion(image));
    }

    /// <summary>Detects the real state; an unknown version is written to error.log.</summary>
    public static PawnIoStatus Current(Func<PawnIoProbe>? probe = null)
    {
        try
        {
            var st = Detect((probe ?? Probe)());
            if (st.State == PawnIoState.Unknown) Log.Error("PawnIO is installed but its version could not be read", "PawnIO");
            return st;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "PawnIO");
            return new(PawnIoState.Unknown, null, "");
        }
    }

    /// <summary>Service ImagePath looks like \SystemRoot\System32\...\PawnIO.sys, System32\drivers\x.sys or \??\C:\...</summary>
    public static string? DriverPath(string? image)
    {
        if (string.IsNullOrWhiteSpace(image)) return null;
        var windir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        image = Environment.ExpandEnvironmentVariables(image.Trim().Trim('"'));
        if (image.StartsWith(@"\??\")) return image[4..];
        if (image.StartsWith(@"\SystemRoot\", StringComparison.OrdinalIgnoreCase)) return Path.Combine(windir, image[12..]);
        return Path.IsPathRooted(image) ? image : Path.Combine(windir, image);
    }

    static string? FileVersion(string? image) =>
        DriverPath(image) is { } path && File.Exists(path) ? FileVersionInfo.GetVersionInfo(path).FileVersion : null;
}
