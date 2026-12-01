using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace FPSMonitor;

/// <summary>Runs PresentMon (ETW, no injection) and keeps each process's last half second of frame times.</summary>
public sealed class FpsSource : IDisposable
{
    // PresentMon's pipe delivers rows in bursts about a second apart, so the window is measured on PresentMon's own
    // frame clock (CPUStartTimeInMs) and the value holds between bursts; only a longer silence means no frames.
    const double WindowMs = 500; // short window: FPS reacts within half a second
    const long SilenceMs = 2000; // wall clock without a row for the process before FPS shows "--"
    readonly Dictionary<int, (Queue<(double T, double Ms)> Frames, long Arrived)> frames = [];
    int pidCol = -1, msCol = -1, timeCol = -1;
    Process? proc;
    JobObject? job; // created on the first start, open for this source's life (the app's life)

    /// <summary>Starts PresentMon if it never started or died (e.g. its ETW session was stopped by another tool).</summary>
    public void EnsureRunning()
    {
        if (proc is { HasExited: false }) return;
        if (proc != null) Log.Error($"PresentMon exited (code {proc.ExitCode}), restarting", "PresentMon");
        proc?.Dispose();
        proc = null;
        Start();
    }

    /// <summary>For diagnostics: PresentMon printed its CSV header / how many frame rows were parsed.</summary>
    public bool HeaderSeen => msCol >= 0;
    public int FrameRows => frameRows;
    int frameRows;

    /// <param name="session">ETW session name; the self-test uses its own so it never stops a running app's session.</param>
    public void Start(string session = "FPSMonitor")
    {
        var exe = Path.Combine(AppContext.BaseDirectory, "Assets", "PresentMon.exe");
        var p = new Process
        {
            StartInfo = new ProcessStartInfo(exe,
                $"--output_stdout --stop_existing_session --session_name {session} --no_console_stats --no_track_input --no_track_gpu")
            { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true },
        };
        p.OutputDataReceived += (_, e) => { if (e.Data != null) OnLine(e.Data, Environment.TickCount64); };
        pidCol = msCol = timeCol = -1; // a new process prints its header again
        lock (frames) frames.Clear();  // and starts its frame clock at zero
        p.Start();           // throws if the exe is missing or blocked; proc stays null so EnsureRunning retries
        proc = p;
        try { (job ??= new JobObject()).Assign(p); }
        catch (Exception ex) { Log.Error(ex, "PresentMon Job Object"); } // PresentMon still works, it just may outlive a crash
        p.BeginOutputReadLine();
    }

    /// <summary>For diagnostics: the running PresentMon is in the job, so it ends when FPSMonitor ends.</summary>
    public bool InJob => job != null && proc != null && job.Contains(proc);

    /// <summary>For diagnostics: PresentMon was started and has not exited.</summary>
    public bool Running => proc is { HasExited: false };

    public void OnLine(string line, long now)
    {
        var cols = line.Split(',');
        if (msCol < 0)
        {
            int Find(string name) => Array.FindIndex(cols, c => c.Equals(name, StringComparison.OrdinalIgnoreCase));
            pidCol = Find("ProcessID");
            msCol = Find("MsBetweenPresents");
            timeCol = Find("CPUStartTimeInMs");
            if (pidCol < 0 || timeCol < 0) msCol = -1; // need all three columns
            return;
        }
        if (cols.Length <= Math.Max(timeCol, Math.Max(pidCol, msCol))
            || !int.TryParse(cols[pidCol], out int pid)
            || !double.TryParse(cols[msCol], NumberStyles.Float, CultureInfo.InvariantCulture, out double ms)
            || ms <= 0
            || !double.TryParse(cols[timeCol], NumberStyles.Float, CultureInfo.InvariantCulture, out double t)) return;

        lock (frames)
        {
            var q = frames.TryGetValue(pid, out var known) ? known.Frames : new();
            q.Enqueue((t, ms));
            while (t - q.Peek().T > WindowMs) q.Dequeue(); // a process's rows come in frame order
            frames[pid] = (q, now);
            frameRows++;
        }
    }

    /// <summary>Average FPS and frame time over the process's newest half second of frames, or null if no row came for 2 s.</summary>
    public (double Fps, double Ms)? Get(int pid, long now)
    {
        lock (frames)
        {
            // Drop processes that stopped drawing so the map does not grow over days of uptime.
            foreach (var (key, p) in frames.ToList())
                if (now - p.Arrived >= SilenceMs) frames.Remove(key);
            if (!frames.TryGetValue(pid, out var known)) return null;
            double avg = known.Frames.Average(f => f.Ms);
            return (1000 / avg, avg);
        }
    }

    public int TrackedProcesses { get { lock (frames) return frames.Count; } }

    public (double Fps, double Ms)? Get(int pid) => Get(pid, Environment.TickCount64);

    // PresentMon is in a KILL_ON_JOB_CLOSE job, so Windows ends it even if FPSMonitor crashes or is killed.
    // If the assignment failed (logged), a crash still leaves it running until the next start's --stop_existing_session.
    public void Dispose()
    {
        try { if (proc is { HasExited: false }) proc.Kill(); } catch { }
        proc?.Dispose();
        job?.Dispose();
    }
}
